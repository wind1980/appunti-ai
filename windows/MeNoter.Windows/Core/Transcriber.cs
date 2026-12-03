using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using Whisper.net;

namespace MeNoter.Core;

/// <summary>Modelli whisper scaricabili (una volta sola, poi restano sul PC).</summary>
public record WhisperModel(string Key, string Label, int SizeMb)
{
    // Le versioni "compresse" (q5) danno praticamente lo stesso testo ma sul processore sono molto più veloci:
    // whisper passa la maggior parte del tempo a leggere i pesi dalla memoria, e i pesi q5 sono 2,5 volte più piccoli.
    public static readonly WhisperModel[] All =
    {
        new("base", "Base – veloce, meno preciso", 142),
        new("small", "Small (versione piena)", 466),
        new("small-q5_1", "Small veloce – consigliato", 182),
        new("large-v3-turbo-q5_0", "Large v3 Turbo veloce – il più preciso, velocità simile a Small", 547),
        new("medium", "Medium (versione piena) – lento", 1530),
    };

    public string FilePath => Path.Combine(Settings.ModelsDir, $"ggml-{Key}.bin");
    public bool Downloaded => File.Exists(FilePath);
    public override string ToString() => $"{Label} ({SizeMb} MB)";

    public static WhisperModel ByKey(string key) =>
        All.FirstOrDefault(m => m.Key == key) ?? All.First(m => m.Key == "small");

    public async Task DownloadAsync(IProgress<double> progress, CancellationToken ct)
    {
        Directory.CreateDirectory(Settings.ModelsDir);
        var url = $"https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-{Key}.bin";
        var part = FilePath + ".part";
        using var http = new HttpClient { Timeout = TimeSpan.FromHours(2) };
        using var resp = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        resp.EnsureSuccessStatusCode();
        long total = resp.Content.Headers.ContentLength ?? (long)SizeMb * 1024 * 1024;
        await using (var src = await resp.Content.ReadAsStreamAsync(ct))
        await using (var dst = File.Create(part))
        {
            var buf = new byte[1 << 16];
            long done = 0;
            int n;
            while ((n = await src.ReadAsync(buf, ct)) > 0)
            {
                await dst.WriteAsync(buf.AsMemory(0, n), ct);
                done += n;
                progress.Report((double)done / total);
            }
        }
        File.Move(part, FilePath, true);
    }
}

/// <summary>Frase trascritta, con chi parla ("Io", "Altri" o vuoto per un audio importato).</summary>
public record Segment(TimeSpan Start, TimeSpan End, string Speaker, string Text);

/// <summary>Trascrizione sul PC con whisper.cpp (Whisper.net): nessun audio esce dal computer.</summary>
public static class Transcriber
{
    // Frasi che whisper "inventa" sul silenzio.
    private static readonly string[] Hallucinations =
    {
        "sottotitoli", "amara.org", "grazie per la visione", "iscriviti al canale", "thank you for watching",
        "sottotitolato", "a cura di qtss",
    };

    /// <summary>Numeri della trascrizione, scritti in trascrizione-log.txt per capire cosa è successo.</summary>
    public class Report
    {
        public List<string> Lines { get; } = new();
        public void Add(string line) => Lines.Add(line);
        public override string ToString() => string.Join(Environment.NewLine, Lines);
    }

    /// <summary>Durata dei blocchi in cui si divide la chiamata: dopo ogni blocco il lavoro è salvato.</summary>
    private const int BlockSeconds = 120;

    /// <summary>
    /// Trascrive la chiamata a blocchi di circa 2 minuti, tutte le tracce per ogni blocco: così il testo già
    /// fatto copre sempre la conversazione intera fino a un certo minuto. Dopo ogni blocco chiama
    /// <paramref name="onBlockDone"/> con lo stato salvabile; con <paramref name="resume"/> riparte da lì.
    /// </summary>
    public static async Task<List<Segment>> RunAsync(
        WhisperModel model,
        string language,
        IReadOnlyList<(string Path, string Speaker)> tracks,
        bool skipSilence,
        Report report,
        IProgress<double> progress,
        Checkpoint? resume,
        Func<Checkpoint, Task> onBlockDone,
        CancellationToken ct)
    {
        // Ripresa: si usano le stesse regole sui silenzi della prima volta, così i blocchi coincidono.
        if (resume != null) skipSilence = resume.SkipSilence;
        var result = resume?.ToSegments() ?? new List<Segment>();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        // Core fisici, non i processori logici: con l'hyper-threading Windows ne conta il doppio, e dare a
        // whisper due thread per core lo rallenta invece di velocizzarlo.
        int threads = CpuInfo.WhisperThreads();
        report.Add($"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  modello {model.Key}, lingua {language}, {threads} thread " +
                   $"({CpuInfo.Describe()}), " + (skipSilence ? "salto dei silenzi attivo" : "audio intero") +
                   (resume != null ? $", RIPRESA da {NoteStore.FormatTime(TimeSpan.FromSeconds(resume.DoneSamples / 16000.0))}" : ""));
        using var factory = WhisperFactory.FromPath(model.FilePath);
        report.Add($"  modello caricato in {clock.Elapsed.TotalSeconds:0.0} s");

        var loaded = tracks.Select(t =>
        {
            var samples = Wav.Read(t.Path);
            float threshold = skipSilence ? Threshold(samples) : 0f;
            return (t.Speaker, Samples: samples, Threshold: threshold);
        }).ToList();
        int length = loaded.Max(l => l.Samples.Length);
        var bounds = BlockBounds(loaded.Select(l => l.Samples).ToList(), length);

        // Quanta voce c'è in ogni blocco di ogni traccia: l'avanzamento si misura su quella.
        var work = new double[bounds.Count - 1, loaded.Count];
        for (int k = 0; k < bounds.Count - 1; k++)
            for (int i = 0; i < loaded.Count; i++)
                work[k, i] = skipSilence
                    ? Regions(loaded[i].Samples, bounds[k], bounds[k + 1], loaded[i].Threshold).Sum(r => r.End - r.Start)
                    : Math.Max(0, Math.Min(bounds[k + 1], loaded[i].Samples.Length) - bounds[k]);
        double totalWork = 0;
        foreach (var w in work) totalWork += w;
        totalWork = Math.Max(1, totalWork);
        for (int i = 0; i < loaded.Count; i++)
        {
            double voice = 0;
            for (int k = 0; k < bounds.Count - 1; k++) voice += work[k, i];
            var (speaker, samples, threshold) = loaded[i];
            report.Add($"Traccia {(speaker.Length > 0 ? speaker : "audio")}: {samples.Length / 16000.0:0} s, " +
                       $"con voce {voice / 16000.0:0} s, livello max {Wav.Rms(samples, 0, samples.Length):0.0000}, soglia {threshold:0.0000}");
        }
        report.Add($"  audio da trascrivere in tutto: {totalWork / 16000 / 60:0.0} min in {bounds.Count - 1} blocchi " +
                   $"(la chiamata dura {length / 16000.0 / 60:0.0} min; ogni traccia si trascrive a parte)");

        long done = resume?.DoneSamples ?? 0;
        double doneWork = 0;
        var kept = new int[loaded.Count];
        var quiet = new int[loaded.Count];
        var invented = new int[loaded.Count];
        var trackTime = new TimeSpan[loaded.Count];

        for (int k = 0; k < bounds.Count - 1; k++)
        {
            int a = bounds[k], b = bounds[k + 1];
            if (b <= done)
            {
                for (int i = 0; i < loaded.Count; i++) doneWork += work[k, i];
                continue;
            }
            var blockSegments = new List<Segment>();
            for (int i = 0; i < loaded.Count; i++)
            {
                ct.ThrowIfCancellationRequested();
                var (speaker, samples, threshold) = loaded[i];
                var trackClock = System.Diagnostics.Stopwatch.StartNew();
                var (compact, map) = skipSilence ? CompactRange(samples, a, b, threshold) : Plain(samples, a, b);
                if (compact.Length >= 8000) // almeno mezzo secondo di voce
                {
                    using var processor = factory.CreateBuilder()
                        .WithLanguage(language)
                        .WithThreads(threads)
                        // Niente ritentativi a temperatura più alta sui pezzi difficili: sull'audio delle chiamate
                        // (compresso, rumoroso) possono moltiplicare i tempi per poco guadagno.
                        .WithTemperatureInc(0f)
                        .Build();
                    using var stream = WavStream(compact);
                    // Sotto questo livello una frase è quasi sempre inventata da whisper sul silenzio.
                    float minRms = Math.Max(0.0008f, threshold * 0.4f);
                    double baseWork = doneWork;
                    await foreach (var seg in processor.ProcessAsync(stream, ct))
                    {
                        progress.Report((baseWork + Math.Min(compact.Length, seg.End.TotalSeconds * 16000)) / totalWork);
                        var text = seg.Text.Trim();
                        if (!Keep(text))
                        {
                            invented[i]++;
                            continue;
                        }
                        var start = ToOriginal(map, seg.Start);
                        var end = ToOriginal(map, seg.End);
                        if (end <= start) end = start + (seg.End - seg.Start);
                        var rms = Wav.Rms(samples, (int)(start.TotalSeconds * 16000), (int)(end.TotalSeconds * 16000));
                        if (rms < minRms)
                        {
                            quiet[i]++;
                            continue;
                        }
                        kept[i]++;
                        blockSegments.Add(new Segment(start, end, speaker, text));
                    }
                }
                doneWork += work[k, i];
                trackTime[i] += trackClock.Elapsed;
                progress.Report(doneWork / totalWork);
            }
            // Blocco finito per tutte le tracce: da qui in poi il lavoro è al sicuro.
            result.AddRange(blockSegments);
            done = b;
            await onBlockDone(Checkpoint.From(result, done, length, skipSilence, model.Key));
        }

        for (int i = 0; i < loaded.Count; i++)
        {
            var name = loaded[i].Speaker.Length > 0 ? loaded[i].Speaker : "audio";
            report.Add($"  {name}: {kept[i]} frasi tenute, {quiet[i]} scartate perché troppo basse, {invented[i]} scartate perché vuote o inventate");
            report.Add($"  {name}: trascritta in {trackTime[i].TotalMinutes:0.0} min");
        }
        progress.Report(1);
        var spent = clock.Elapsed;
        double callSec = length / 16000.0;
        report.Add($"Tempo totale: {spent.TotalMinutes:0.0} min per {callSec / 60:0.0} min di chiamata " +
                   $"({(spent.TotalSeconds > 0 ? callSec / spent.TotalSeconds : 0):0.0}× più veloce del parlato)" +
                   (resume != null ? " (solo la parte ripresa)" : ""));
        return Clean(result);
    }

    /// <summary>Toglie l'eco e mette le frasi in ordine di tempo (anche per una trascrizione parziale).</summary>
    public static List<Segment> Clean(List<Segment> segments)
    {
        var final = RemoveEcho(segments).OrderBy(s => s.Start).ToList();
        return final;
    }

    /// <summary>Pezzo di voce: dove sta nell'audio compattato e dove nell'originale (in campioni).</summary>
    private readonly record struct Piece(int CompactStart, int OriginalStart, int Length);

    /// <summary>
    /// Confini dei blocchi: ogni circa 2 minuti, nel punto più silenzioso degli ultimi 10 secondi
    /// (somma di tutte le tracce), per non tagliare una frase a metà. Sempre gli stessi a parità di audio:
    /// una ripresa ritrova esattamente i blocchi della prima volta.
    /// </summary>
    private static List<int> BlockBounds(List<float[]> tracks, int length)
    {
        const int win = 8000;
        int block = BlockSeconds * 16000;
        var bounds = new List<int> { 0 };
        int target = block;
        while (target < length - block / 3)
        {
            int best = target;
            double bestRms = double.MaxValue;
            for (int w = target - 20 * win; w <= target; w += win)
            {
                if (w <= bounds[^1] + win) continue;
                double r = tracks.Sum(t => (double)Wav.Rms(t, w, w + win));
                if (r < bestRms)
                {
                    bestRms = r;
                    best = w;
                }
            }
            bounds.Add(best);
            target = best + block;
        }
        bounds.Add(length);
        return bounds;
    }

    /// <summary>
    /// Soglia della voce per una traccia: appena sopra il rumore di fondo, e comunque molto sotto il volume
    /// della voce. Prudente: le chiamate arrivano spesso a volume basso, e una voce bassa non deve mai essere
    /// scambiata per silenzio.
    /// </summary>
    private static float Threshold(float[] s)
    {
        const int win = 8000; // finestre da 0,5 s
        int windows = s.Length / win + 1;
        var rms = new float[windows];
        for (int w = 0; w < windows; w++) rms[w] = Wav.Rms(s, w * win, (w + 1) * win);
        var sorted = rms.OrderBy(v => v).ToArray();
        float floor = sorted[(int)(sorted.Length * 0.2)];   // rumore di fondo
        float loud = sorted[(int)(sorted.Length * 0.95)];   // voce piena
        return Math.Max(0.0012f, Math.Min(floor * 2.5f + 0.0005f, loud * 0.25f));
    }

    /// <summary>Tratti con voce tra a e b (con 1 s di margine; pause sotto 2 s unite allo stesso tratto).</summary>
    private static List<(int Start, int End)> Regions(float[] s, int a, int b, float threshold)
    {
        const int win = 8000;
        b = Math.Min(b, s.Length);
        var regions = new List<(int Start, int End)>();
        for (int w0 = a; w0 < b; w0 += win)
        {
            if (Wav.Rms(s, w0, Math.Min(b, w0 + win)) < threshold) continue;
            int x = Math.Max(a, w0 - 2 * win);
            int y = Math.Min(b, w0 + win + 2 * win);
            if (regions.Count > 0 && x <= regions[^1].End + 2 * 16000)
                regions[^1] = (regions[^1].Start, Math.Max(regions[^1].End, y));
            else
                regions.Add((x, y));
        }
        return regions;
    }

    /// <summary>Tratti con voce di un blocco messi uno dopo l'altro, separati da 0,3 s di silenzio.</summary>
    private static (float[] Compact, List<Piece> Map) CompactRange(float[] s, int a, int b, float threshold)
    {
        const int gap = 4800;
        var regions = Regions(s, a, b, threshold);
        var map = new List<Piece>();
        int length = regions.Sum(r => r.End - r.Start + gap);
        var compact = new float[Math.Max(0, length)];
        int pos = 0;
        foreach (var (x, y) in regions)
        {
            Array.Copy(s, x, compact, pos, y - x);
            map.Add(new Piece(pos, x, y - x));
            pos += y - x + gap;
        }
        return (compact, map);
    }

    /// <summary>Blocco intero, senza salto dei silenzi.</summary>
    private static (float[] Compact, List<Piece> Map) Plain(float[] s, int a, int b)
    {
        b = Math.Min(b, s.Length);
        if (b <= a) return (Array.Empty<float>(), new List<Piece>());
        var part = new float[b - a];
        Array.Copy(s, a, part, 0, b - a);
        return (part, new List<Piece> { new(0, a, b - a) });
    }

    private static TimeSpan ToOriginal(List<Piece> map, TimeSpan compactTime)
    {
        int c = (int)(compactTime.TotalSeconds * 16000);
        var piece = map.LastOrDefault(p => p.CompactStart <= c);
        if (piece.Length == 0) return compactTime;
        int offset = Math.Min(c - piece.CompactStart, piece.Length);
        return TimeSpan.FromSeconds((piece.OriginalStart + offset) / 16000.0);
    }

    /// <summary>WAV 16 kHz mono 16 bit in memoria, il formato che legge whisper.</summary>
    private static MemoryStream WavStream(float[] samples)
    {
        var ms = new MemoryStream();
        using (var writer = new NAudio.Wave.WaveFileWriter(new NAudio.Utils.IgnoreDisposeStream(ms), Wav.Format))
            writer.WriteSamples(samples, 0, samples.Length);
        ms.Position = 0;
        return ms;
    }

    private static bool Keep(string text)
    {
        if (text.Length < 2) return false;
        if ((text.StartsWith('[') && text.EndsWith(']')) || (text.StartsWith('(') && text.EndsWith(')'))) return false;
        var lower = text.ToLowerInvariant();
        return !Hallucinations.Any(h => lower.Contains(h));
    }

    /// <summary>
    /// Con le casse (senza cuffie) il microfono riprende anche gli altri: le frasi di "Io" che ripetono
    /// quasi uguali una frase di "Altri" nello stesso momento sono eco e si tolgono.
    /// </summary>
    private static List<Segment> RemoveEcho(List<Segment> segs)
    {
        var others = segs.Where(s => s.Speaker == "Altri").ToList();
        if (others.Count == 0) return segs;
        return segs.Where(s =>
        {
            if (s.Speaker != "Io") return true;
            var words = Words(s.Text);
            if (words.Count == 0) return false;
            foreach (var o in others)
            {
                if (o.End < s.Start - TimeSpan.FromSeconds(1) || o.Start > s.End + TimeSpan.FromSeconds(1)) continue;
                var ow = Words(o.Text);
                int common = words.Count(ow.Contains);
                if (common >= Math.Max(2, words.Count * 0.6)) return false;
            }
            return true;
        }).ToList();
    }

    private static HashSet<string> Words(string s) =>
        Regex.Split(s.ToLowerInvariant(), @"[^\p{L}\p{N}]+").Where(w => w.Length > 2).ToHashSet();

    /// <summary>Testo leggibile: "[mm:ss] Io: …", frasi vicine della stessa persona unite in un paragrafo.</summary>
    public static string Format(List<Segment> segs)
    {
        var sb = new StringBuilder();
        Segment? current = null;
        var text = new StringBuilder();
        void FlushParagraph()
        {
            if (current == null) return;
            sb.Append('[').Append(NoteStore.FormatTime(current.Start)).Append("] ");
            if (current.Speaker.Length > 0) sb.Append(current.Speaker).Append(": ");
            sb.AppendLine(text.ToString().Trim()).AppendLine();
            text.Clear();
        }
        TimeSpan lastEnd = TimeSpan.Zero;
        foreach (var s in segs)
        {
            bool same = current != null && s.Speaker == current.Speaker
                        && s.Start - lastEnd < TimeSpan.FromSeconds(2) && text.Length < 700;
            if (!same)
            {
                FlushParagraph();
                current = s;
            }
            text.Append(' ').Append(s.Text);
            lastEnd = s.End;
        }
        FlushParagraph();
        return sb.ToString().TrimEnd() + Environment.NewLine;
    }
}

/// <summary>
/// Trascrizione a metà, salvata in trascrizione-parziale.json dopo ogni blocco: permette di riprendere
/// da dove si era fermata (app chiusa, PC spento, annullata).
/// </summary>
public class Checkpoint
{
    public long DoneSamples { get; set; }
    public long TotalSamples { get; set; }
    public bool SkipSilence { get; set; }
    public string Model { get; set; } = "";
    public DateTime UpdatedAt { get; set; }
    public List<SegmentDto> Segments { get; set; } = new();

    public class SegmentDto
    {
        public double Start { get; set; }
        public double End { get; set; }
        public string Speaker { get; set; } = "";
        public string Text { get; set; } = "";
    }

    public TimeSpan DoneTime => TimeSpan.FromSeconds(DoneSamples / 16000.0);
    public TimeSpan TotalTime => TimeSpan.FromSeconds(TotalSamples / 16000.0);

    public static Checkpoint From(List<Segment> segments, long done, long total, bool skipSilence, string model) => new()
    {
        DoneSamples = done,
        TotalSamples = total,
        SkipSilence = skipSilence,
        Model = model,
        UpdatedAt = DateTime.Now,
        Segments = segments.Select(s => new SegmentDto
        {
            Start = s.Start.TotalSeconds, End = s.End.TotalSeconds, Speaker = s.Speaker, Text = s.Text,
        }).ToList(),
    };

    public List<Segment> ToSegments() =>
        Segments.Select(d => new Segment(TimeSpan.FromSeconds(d.Start), TimeSpan.FromSeconds(d.End), d.Speaker, d.Text)).ToList();

    public static Checkpoint? Load(string path)
    {
        try
        {
            return File.Exists(path) ? System.Text.Json.JsonSerializer.Deserialize<Checkpoint>(File.ReadAllText(path)) : null;
        }
        catch
        {
            return null;
        }
    }

    public void Save(string path)
    {
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, System.Text.Json.JsonSerializer.Serialize(this));
        File.Move(tmp, path, true);
    }
}
