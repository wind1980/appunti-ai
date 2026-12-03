using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Automation;

namespace MeNoter.Core;

/// <summary>Stato del microfono nell'app della call.</summary>
public enum CallMicState
{
    /// <summary>Nessuna call trovata o pulsante del microfono non leggibile: si registra normalmente.</summary>
    Unknown,
    On,
    Muted,
}

/// <summary>
/// Capisce se nella call (Teams, Meet nel browser, Zoom, Webex…) hai il microfono acceso o silenziato,
/// leggendo con l'automazione dell'interfaccia di Windows (la stessa dei lettori di schermo) il nome del
/// pulsante del microfono: «Riattiva microfono»/«Unmute» = silenziato, «Disattiva microfono»/«Mute» = acceso.
/// Non tocca nulla nella call. Microsoft ha ritirato a giugno 2026 l'API locale di Teams che dava questo stato.
/// </summary>
public sealed class CallMuteWatcher : IDisposable
{
    public event Action<CallMicState, string?>? Changed;

    public CallMicState State { get; private set; } = CallMicState.Unknown;
    public string? App { get; private set; }

    private readonly Thread _thread;
    private volatile bool _stop;
    private AutomationElement? _button;
    private string? _buttonApp;
    private DateTime _lastScan = DateTime.MinValue;

    // App di chiamata (processo → nome). Per i browser serve anche il titolo della finestra.
    private static readonly Dictionary<string, string> Apps = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ms-teams"] = "Teams", ["Teams"] = "Teams", ["Zoom"] = "Zoom",
        ["CiscoCollabHost"] = "Webex", ["webexmta"] = "Webex", ["atmgr"] = "Webex", ["Webex"] = "Webex",
        ["Skype"] = "Skype", ["slack"] = "Slack",
    };

    private static readonly Dictionary<string, string> Browsers = new(StringComparer.OrdinalIgnoreCase)
    {
        ["chrome"] = "Chrome", ["msedge"] = "Edge", ["firefox"] = "Firefox", ["brave"] = "Brave", ["opera"] = "Opera",
    };

    private static readonly (string Word, string Name)[] BrowserCalls =
    {
        ("Meet", "Meet"), ("Teams", "Teams"), ("Webex", "Webex"), ("Zoom", "Zoom"), ("Whereby", "Whereby"), ("Jitsi", "Jitsi"),
    };

    // Il pulsante propone di riaccendere il microfono → ora è silenziato.
    private static readonly Regex OffersUnmute = new(
        @"^\s*(riattiva|attiva|unmute|turn on|enable)\b.{0,30}\b(audio|microfono|il microfono|mic|microphone)\b|^\s*(unmute|riattiva audio)\s*(\(|$)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    // Il pulsante propone di silenziare → ora il microfono è acceso.
    private static readonly Regex OffersMute = new(
        @"^\s*(disattiva|mute|turn off|disable)\b.{0,30}\b(audio|microfono|il microfono|mic|microphone)\b|^\s*(mute|disattiva audio)\s*(\(|$)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    // Pulsanti con parole simili che non sono il proprio microfono.
    private static readonly Regex NotMine = new(
        @"\b(tutti|all|everyone|partecipant|participant|altoparlant|speaker|computer|condivi|shar|video|camera|fotocamera)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public CallMuteWatcher()
    {
        _thread = new Thread(Loop) { IsBackground = true, Name = "Stato microfono della call" };
        _thread.SetApartmentState(ApartmentState.STA); // l'automazione dell'interfaccia vuole un thread STA
        _thread.Start();
    }

    private void Loop()
    {
        while (!_stop)
        {
            CallMicState state;
            string? app;
            try
            {
                (state, app) = Detect();
            }
            catch
            {
                (state, app) = (CallMicState.Unknown, null);
                _button = null;
            }
            if (state != State || app != App)
            {
                State = state;
                App = app;
                Changed?.Invoke(state, app);
            }
            Thread.Sleep(400);
        }
    }

    private (CallMicState, string?) Detect()
    {
        // Pulsante già trovato: si rilegge solo il suo nome (veloce).
        if (_button != null)
        {
            try
            {
                var s = Classify(_button.Current.Name);
                if (s != CallMicState.Unknown && !_button.Current.IsOffscreen) return (s, _buttonApp);
            }
            catch (ElementNotAvailableException)
            {
            }
            _button = null;
        }
        // Ricerca completa al massimo ogni 3 secondi (nei browser può essere lenta): nel frattempo vale l'ultimo stato.
        if ((DateTime.Now - _lastScan).TotalSeconds < 3) return (State, App);
        _lastScan = DateTime.Now;
        var windows = CallWindows();
        foreach (var w in windows)
        {
            if (w.Browser) WakeBrowserAccessibility(w.Hwnd);
            var found = FindMicButton(w.Hwnd, null);
            if (found == null) continue;
            _button = found.Value.Button;
            _buttonApp = w.App;
            _browserHwnd = w.Browser ? w.Hwnd : IntPtr.Zero;
            _browserCall = w.CallWord;
            return (found.Value.State, w.App);
        }
        // Call nel browser con la scheda non in primo piano: la pagina non è leggibile, ma finché la scheda
        // della call è ancora aperta (il titolo della finestra è di un'altra scheda) vale l'ultimo stato visto.
        if (_browserHwnd != IntPtr.Zero && IsWindow(_browserHwnd) && State != CallMicState.Unknown && _browserCall != null)
        {
            var title = WindowTitle(_browserHwnd);
            if (!title.Contains(_browserCall, StringComparison.OrdinalIgnoreCase) && HasTab(_browserHwnd, _browserCall))
                return (State, App?.EndsWith(BackgroundTab) == true ? App : App + BackgroundTab);
        }
        _browserHwnd = IntPtr.Zero;
        return (CallMicState.Unknown, null);
    }

    private const string BackgroundTab = ", scheda non in primo piano";
    private IntPtr _browserHwnd;
    private string? _browserCall;

    /// <summary>Cerca nella finestra il pulsante del proprio microfono; con <paramref name="seen"/> annota i nomi simili.</summary>
    private static (AutomationElement Button, CallMicState State)? FindMicButton(IntPtr hwnd, List<string>? seen)
    {
        var root = AutomationElement.FromHandle(hwnd);
        var buttons = root.FindAll(TreeScope.Descendants,
            new OrCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.CheckBox)));
        seen?.Add($"   {buttons.Count} pulsanti leggibili");
        foreach (AutomationElement b in buttons)
        {
            string name;
            try
            {
                name = b.Current.Name;
            }
            catch
            {
                continue;
            }
            var s = Classify(name);
            if (seen != null && Regex.IsMatch(name ?? "", "micro|mic\\b|mute|audio", RegexOptions.IgnoreCase))
                seen.Add($"   • «{name}» → {(s == CallMicState.Muted ? "silenziato" : s == CallMicState.On ? "acceso" : "non usato")}");
            if (s == CallMicState.Unknown) continue;
            if (seen == null) return (b, s);
        }
        return null;
    }

    /// <summary>La scheda della call è ancora aperta nella finestra del browser?</summary>
    private static bool HasTab(IntPtr hwnd, string word)
    {
        try
        {
            var tabs = AutomationElement.FromHandle(hwnd).FindAll(TreeScope.Descendants,
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.TabItem));
            foreach (AutomationElement t in tabs)
                if ((t.Current.Name ?? "").Contains(word, StringComparison.OrdinalIgnoreCase)) return true;
        }
        catch
        {
        }
        return false;
    }

    /// <summary>
    /// Chrome ed Edge preparano i pulsanti della pagina per l'accessibilità solo quando qualcuno li chiede
    /// alla finestra della pagina: questo messaggio è lo stesso che manda un lettore di schermo.
    /// </summary>
    private static void WakeBrowserAccessibility(IntPtr hwnd)
    {
        EnumChildWindows(hwnd, (child, _) =>
        {
            if (WindowClass(child) == "Chrome_RenderWidgetHostHWND")
            {
                SendMessageTimeout(child, WM_GETOBJECT, IntPtr.Zero, new IntPtr(OBJID_CLIENT), SMTO_ABORTIFHUNG, 500, out _);
                var iid = IID_IAccessible;
                if (AccessibleObjectFromWindow(child, OBJID_CLIENT, ref iid, out var acc) == 0 && acc != null)
                    Marshal.ReleaseComObject(acc);
            }
            return true;
        }, IntPtr.Zero);
    }

    /// <summary>Verifica a richiesta (Impostazioni): cosa vede MeNoter adesso, per capire perché un'app non viene letta.</summary>
    public static string Diagnose()
    {
        var sb = new StringBuilder();
        var windows = CallWindows();
        if (windows.Count(w => !w.Taskbar) == 0)
            sb.AppendLine("Non vedo finestre di call aperte (Teams, Zoom, Webex o una scheda del browser con Meet, Teams, Webex, Zoom nel titolo).\n" +
                          "Per le call nel browser, la scheda della call deve essere quella in primo piano.\n");
        CallMicState result = CallMicState.Unknown;
        string? where = null;
        foreach (var w in windows)
        {
            sb.AppendLine(w.Taskbar ? "Barra delle applicazioni:" : $"{w.App}: «{WindowTitle(w.Hwnd)}»");
            try
            {
                if (w.Browser)
                {
                    WakeBrowserAccessibility(w.Hwnd);
                    Thread.Sleep(1500); // il browser prepara la pagina per l'accessibilità
                }
                var seen = new List<string>();
                FindMicButton(w.Hwnd, seen);
                foreach (var line in seen) sb.AppendLine(line);
                var found = FindMicButton(w.Hwnd, null);
                if (found != null && result == CallMicState.Unknown)
                {
                    result = found.Value.State;
                    where = w.App;
                }
            }
            catch (Exception ex)
            {
                sb.AppendLine("   errore: " + ex.Message);
            }
            sb.AppendLine();
        }
        sb.Insert(0, result switch
        {
            CallMicState.Muted => $"✅ Risultato: microfono SILENZIATO in {where}\n\n",
            CallMicState.On => $"✅ Risultato: microfono ACCESO in {where}\n\n",
            _ => "⚠ Risultato: non trovo il pulsante del microfono di una call\n\n",
        });
        return sb.ToString().TrimEnd();
    }

    public static CallMicState Classify(string? name)
    {
        if (string.IsNullOrWhiteSpace(name) || NotMine.IsMatch(name)) return CallMicState.Unknown;
        if (OffersUnmute.IsMatch(name)) return CallMicState.Muted;
        if (OffersMute.IsMatch(name)) return CallMicState.On;
        return CallMicState.Unknown;
    }

    private readonly record struct CallWindow(IntPtr Hwnd, string App, bool Browser, bool Taskbar, string? CallWord);

    /// <summary>
    /// Finestre visibili delle app di chiamata (e dei browser con una call aperta), poi la barra delle applicazioni:
    /// in Windows 11, durante una call, accanto all'orologio c'è il pulsante del microfono della call
    /// (vale per tutte le app che lo usano, anche con la finestra della call ridotta a icona).
    /// </summary>
    private static List<CallWindow> CallWindows()
    {
        var list = new List<CallWindow>();
        var taskbars = new List<CallWindow>();
        var names = new Dictionary<uint, string>();
        EnumWindows((hwnd, _) =>
        {
            if (!IsWindowVisible(hwnd)) return true;
            GetWindowThreadProcessId(hwnd, out uint pid);
            if (!names.TryGetValue(pid, out var proc))
            {
                try
                {
                    using var p = Process.GetProcessById((int)pid);
                    proc = p.ProcessName;
                }
                catch
                {
                    proc = "";
                }
                names[pid] = proc;
            }
            var cls = WindowClass(hwnd);
            if (cls is "Shell_TrayWnd" or "Shell_SecondaryTrayWnd")
            {
                taskbars.Add(new CallWindow(hwnd, "barra delle applicazioni", false, true, null));
                return true;
            }
            var title = WindowTitle(hwnd);
            if (title.Length == 0) return true;
            if (Apps.TryGetValue(proc, out var app)) list.Add(new CallWindow(hwnd, app, false, false, null));
            else if (Browsers.ContainsKey(proc))
            {
                foreach (var (word, n) in BrowserCalls)
                    if (title.Contains(word, StringComparison.OrdinalIgnoreCase))
                    {
                        list.Add(new CallWindow(hwnd, $"{n} ({Browsers[proc]})", true, false, word));
                        break;
                    }
            }
            return true;
        }, IntPtr.Zero);
        list.AddRange(taskbars);
        return list;
    }

    private static string WindowClass(IntPtr hwnd)
    {
        var sb = new StringBuilder(256);
        GetClassName(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    private static string WindowTitle(IntPtr hwnd)
    {
        var sb = new StringBuilder(512);
        GetWindowText(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    public void Dispose() => _stop = true;

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool EnumChildWindows(IntPtr parent, EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam, uint flags, uint timeout, out IntPtr result);

    [DllImport("oleacc.dll")]
    private static extern int AccessibleObjectFromWindow(IntPtr hwnd, int objectId, ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object? acc);

    private const uint WM_GETOBJECT = 0x003D, SMTO_ABORTIFHUNG = 0x0002;
    private const int OBJID_CLIENT = -4;
    private static readonly Guid IID_IAccessible = new("618736E0-3C3D-11CF-810C-00AA00389B71");

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder text, int count);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
}
