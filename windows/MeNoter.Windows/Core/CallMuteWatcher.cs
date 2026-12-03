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
        // Ricerca completa al massimo ogni 3 secondi (nei browser può essere lenta).
        if ((DateTime.Now - _lastScan).TotalSeconds < 3) return (CallMicState.Unknown, null);
        _lastScan = DateTime.Now;
        foreach (var (hwnd, appName) in CallWindows())
        {
            var root = AutomationElement.FromHandle(hwnd);
            var buttons = root.FindAll(TreeScope.Descendants,
                new OrCondition(
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.CheckBox)));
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
                if (s == CallMicState.Unknown) continue;
                _button = b;
                _buttonApp = appName;
                return (s, appName);
            }
        }
        return (CallMicState.Unknown, null);
    }

    public static CallMicState Classify(string? name)
    {
        if (string.IsNullOrWhiteSpace(name) || NotMine.IsMatch(name)) return CallMicState.Unknown;
        if (OffersUnmute.IsMatch(name)) return CallMicState.Muted;
        if (OffersMute.IsMatch(name)) return CallMicState.On;
        return CallMicState.Unknown;
    }

    /// <summary>
    /// Finestre visibili delle app di chiamata (e dei browser con una call aperta), poi la barra delle applicazioni:
    /// in Windows 11, durante una call, accanto all'orologio c'è il pulsante del microfono della call
    /// (vale per tutte le app che lo usano, anche con la finestra della call ridotta a icona).
    /// </summary>
    private static List<(IntPtr Hwnd, string App)> CallWindows()
    {
        var list = new List<(IntPtr, string)>();
        var taskbars = new List<(IntPtr, string)>();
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
                taskbars.Add((hwnd, "barra delle applicazioni"));
                return true;
            }
            var title = WindowTitle(hwnd);
            if (title.Length == 0) return true;
            if (Apps.TryGetValue(proc, out var app)) list.Add((hwnd, app));
            else if (Browsers.ContainsKey(proc))
            {
                foreach (var (word, n) in BrowserCalls)
                    if (title.Contains(word, StringComparison.OrdinalIgnoreCase))
                    {
                        list.Add((hwnd, $"{n} ({Browsers[proc]})"));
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

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder text, int count);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
}
