using System.Runtime.InteropServices;

namespace MeNoter.Core;

/// <summary>
/// Core del processore per whisper. Environment.ProcessorCount conta i processori logici
/// (con l'hyper-threading il doppio dei core veri): whisper va più veloce con un thread per core fisico.
/// </summary>
public static class CpuInfo
{
    private const int RelationProcessorCore = 0;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetLogicalProcessorInformationEx(int relationship, IntPtr buffer, ref uint length);

    private static (int Physical, int Performance)? _cache;

    /// <summary>Core fisici e, sui processori ibridi Intel (P-core + E-core), quanti sono quelli "performance".</summary>
    public static (int Physical, int Performance) Cores()
    {
        if (_cache is { } c) return c;
        int physical = 0, perf = 0;
        try
        {
            uint len = 0;
            GetLogicalProcessorInformationEx(RelationProcessorCore, IntPtr.Zero, ref len);
            if (len > 0)
            {
                var buf = Marshal.AllocHGlobal((int)len);
                try
                {
                    if (GetLogicalProcessorInformationEx(RelationProcessorCore, buf, ref len))
                    {
                        var classes = new List<byte>();
                        int offset = 0;
                        while (offset < len)
                        {
                            // SYSTEM_LOGICAL_PROCESSOR_INFORMATION_EX: Relationship (4), Size (4),
                            // poi PROCESSOR_RELATIONSHIP: Flags (1), EfficiencyClass (1), ...
                            int size = Marshal.ReadInt32(buf, offset + 4);
                            if (size <= 0) break;
                            classes.Add(Marshal.ReadByte(buf, offset + 9));
                            offset += size;
                        }
                        physical = classes.Count;
                        byte top = classes.Count > 0 ? classes.Max() : (byte)0;
                        perf = classes.Count(x => x == top);
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(buf);
                }
            }
        }
        catch
        {
            // Se la lettura non riesce si stima dai processori logici.
        }
        if (physical <= 0) physical = Math.Max(1, Environment.ProcessorCount / 2);
        if (perf <= 0) perf = physical;
        _cache = (physical, perf);
        return _cache.Value;
    }

    /// <summary>
    /// Thread per whisper: un thread per core fisico, lasciandone uno libero perché il PC resti usabile
    /// quando i core sono tanti. Sui processori ibridi si usano tutti i core fisici: whisper divide il
    /// lavoro a pezzi piccoli, quindi anche gli E-core aiutano.
    /// </summary>
    public static int WhisperThreads()
    {
        var (physical, _) = Cores();
        int t = physical >= 6 ? physical - 1 : physical;
        return Math.Clamp(t, 2, 16);
    }

    public static string Describe()
    {
        var (physical, perf) = Cores();
        return perf < physical
            ? $"{physical} core fisici, di cui {perf} performance; {Environment.ProcessorCount} processori logici"
            : $"{physical} core fisici, {Environment.ProcessorCount} processori logici";
    }
}
