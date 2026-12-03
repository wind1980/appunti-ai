using System.Text.Json;
using System.Windows;
using System.Windows.Media.Imaging;

namespace MeNoter.Core;

/// <summary>
/// Appunto preso durante (o dopo) la registrazione: un testo o uno screenshot, al minuto in cui è stato preso.
/// <see cref="UseInAi"/> decide se entra nelle richieste a Claude (riassunti, mappe, domande…).
/// </summary>
public class Annotation
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..10];

    /// <summary>Minuto della registrazione (in secondi); null = appunto generale, aggiunto dopo.</summary>
    public double? AtSec { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>"testo" oppure "immagine".</summary>
    public string Kind { get; set; } = "testo";

    public string? Text { get; set; }

    /// <summary>Nome del file nella cartella "allegati" della nota.</summary>
    public string? ImageFile { get; set; }

    /// <summary>Se true l'appunto viene mandato a Claude insieme alla trascrizione.</summary>
    public bool UseInAi { get; set; } = true;

    public bool IsImage => Kind == "immagine";

    public string TimeLabel => AtSec is double s ? NoteStore.FormatTime(TimeSpan.FromSeconds(s)) : "dopo";
}

/// <summary>Lettura e scrittura degli appunti di una nota (appunti.json + cartella allegati).</summary>
public static class Annotations
{
    private static readonly object Gate = new();

    public static List<Annotation> Load(Note note)
    {
        lock (Gate)
        {
            try
            {
                if (File.Exists(note.AnnotationsPath))
                    return JsonSerializer.Deserialize<List<Annotation>>(File.ReadAllText(note.AnnotationsPath)) ?? new();
            }
            catch
            {
                // File rovinato: meglio un elenco vuoto che un errore durante la riunione.
            }
            return new();
        }
    }

    public static void Save(Note note, List<Annotation> list)
    {
        lock (Gate)
        {
            var ordered = list.OrderBy(a => a.AtSec ?? double.MaxValue).ThenBy(a => a.CreatedAt).ToList();
            var tmp = note.AnnotationsPath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(ordered, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(tmp, note.AnnotationsPath, true);
        }
    }

    public static Annotation AddText(Note note, string text, double? atSec, bool useInAi = true)
    {
        var a = new Annotation { Kind = "testo", Text = text.Trim(), AtSec = atSec, UseInAi = useInAi };
        Update(note, list => list.Add(a));
        return a;
    }

    public static Annotation AddImage(Note note, byte[] bytes, string extension, double? atSec, bool useInAi = true, string? comment = null)
    {
        Directory.CreateDirectory(note.AttachmentsDir);
        var stamp = atSec is double s ? NoteStore.FormatTime(TimeSpan.FromSeconds(s)).Replace(':', '.') : "dopo";
        var name = $"screenshot {stamp} {DateTime.Now:HHmmss}{extension}";
        File.WriteAllBytes(Path.Combine(note.AttachmentsDir, name), bytes);
        var a = new Annotation
        {
            Kind = "immagine", ImageFile = name, AtSec = atSec, UseInAi = useInAi,
            Text = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
        };
        Update(note, list => list.Add(a));
        return a;
    }

    public static void Update(Note note, Action<List<Annotation>> change)
    {
        lock (Gate)
        {
            var list = Load(note);
            change(list);
            Save(note, list);
        }
    }

    public static string ImagePath(Note note, Annotation a) => Path.Combine(note.AttachmentsDir, a.ImageFile ?? "");

    /// <summary>
    /// Immagine negli Appunti di Windows: dal formato PNG di browser ed Electron, dall'immagine standard
    /// (Strumento di cattura, Stamp) o da un file immagine copiato in Esplora file.
    /// </summary>
    public static (byte[] Bytes, string Ext)? ClipboardImage()
    {
        try
        {
            if (Clipboard.ContainsFileDropList())
            {
                var file = Clipboard.GetFileDropList().Cast<string>().FirstOrDefault(Note.IsImage);
                if (file != null) return (File.ReadAllBytes(file), Path.GetExtension(file).ToLowerInvariant());
            }
            if (Clipboard.GetData("PNG") is MemoryStream png) return (png.ToArray(), ".png");
            if (Clipboard.ContainsImage() && Clipboard.GetImage() is { } bitmap)
            {
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using var ms = new MemoryStream();
                encoder.Save(ms);
                return (ms.ToArray(), ".png");
            }
        }
        catch
        {
            // Appunti occupati da un'altra app.
        }
        return null;
    }
}
