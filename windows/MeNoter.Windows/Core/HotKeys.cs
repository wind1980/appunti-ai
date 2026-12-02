using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace MeNoter.Core;

/// <summary>
/// Scorciatoie da tastiera che funzionano anche quando MeNoter non è in primo piano (es. durante una call
/// su Teams): attive solo mentre si registra.
/// Ctrl+Alt+N appunto scritto · Ctrl+Alt+S cattura una parte dello schermo · Ctrl+Alt+V incolla dagli Appunti.
/// </summary>
public sealed class HotKeys : IDisposable
{
    public const int Note = 1, Snip = 2, Paste = 3, Mute = 4;

    private const uint MOD_ALT = 0x0001, MOD_CONTROL = 0x0002, MOD_NOREPEAT = 0x4000;
    private const int WM_HOTKEY = 0x0312;

    private readonly HwndSource _source;
    private readonly Action<int> _onHotKey;
    private readonly List<int> _registered = new();

    public HotKeys(IntPtr hwnd, Action<int> onHotKey)
    {
        _source = HwndSource.FromHwnd(hwnd);
        _onHotKey = onHotKey;
        _source.AddHook(Hook);
    }

    /// <summary>Registra le tre scorciatoie; restituisce quelle già usate da un'altra app.</summary>
    public List<string> Register()
    {
        var failed = new List<string>();
        foreach (var (id, key, label) in new[] { (Note, 0x4E, "Ctrl+Alt+N"), (Snip, 0x53, "Ctrl+Alt+S"), (Paste, 0x56, "Ctrl+Alt+V"), (Mute, 0x4D, "Ctrl+Alt+M") })
        {
            if (RegisterHotKey(_source.Handle, id, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, (uint)key)) _registered.Add(id);
            else failed.Add(label);
        }
        return failed;
    }

    public void Unregister()
    {
        foreach (var id in _registered) UnregisterHotKey(_source.Handle, id);
        _registered.Clear();
    }

    private IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && _registered.Contains(wParam.ToInt32()))
        {
            _onHotKey(wParam.ToInt32());
            handled = true;
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        Unregister();
        _source.RemoveHook(Hook);
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll")]
    public static extern uint GetClipboardSequenceNumber();
}
