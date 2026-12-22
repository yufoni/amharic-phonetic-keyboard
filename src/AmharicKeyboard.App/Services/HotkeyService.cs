using System.Windows.Interop;
using AmharicKeyboard.App.Native;

namespace AmharicKeyboard.App.Services;

/// <summary>
/// Registers global system hotkeys (Ctrl+Alt+A and Ctrl+Alt+Y) on a hidden message-only HwndSource.
/// </summary>
public sealed class HotkeyService : IDisposable
{
    public const int HotkeyToggleAmharicId = 1;
    public const int HotkeyToggleUnicodeId = 2;

    private readonly HwndSource _hwndSource;
    private bool _disposed;

    public event Action? ToggleAmharicPressed;
    public event Action? ToggleUnicodePressed;

    public bool AmharicHotkeyRegistered { get; private set; }
    public bool UnicodeHotkeyRegistered { get; private set; }

    public HotkeyService()
    {
        var parameters = new HwndSourceParameters("AmharicKeyboardHotkeySink")
        {
            Width = 0,
            Height = 0,
            PositionX = 0,
            PositionY = 0,
            WindowStyle = 0,
            ParentWindow = new IntPtr(-3) // HWND_MESSAGE
        };

        _hwndSource = new HwndSource(parameters);
        _hwndSource.AddHook(WndProc);

        AmharicHotkeyRegistered = Win32Interop.RegisterHotKey(
            _hwndSource.Handle,
            HotkeyToggleAmharicId,
            Win32Interop.MOD_CONTROL | Win32Interop.MOD_ALT | Win32Interop.MOD_NOREPEAT,
            'A');

        UnicodeHotkeyRegistered = Win32Interop.RegisterHotKey(
            _hwndSource.Handle,
            HotkeyToggleUnicodeId,
            Win32Interop.MOD_CONTROL | Win32Interop.MOD_ALT | Win32Interop.MOD_NOREPEAT,
            'Y');
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Win32Interop.WM_HOTKEY)
        {
            int id = wParam.ToInt32();
            if (id == HotkeyToggleAmharicId)
            {
                ToggleAmharicPressed?.Invoke();
                handled = true;
            }
            else if (id == HotkeyToggleUnicodeId)
            {
                ToggleUnicodePressed?.Invoke();
                handled = true;
            }
        }

        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        if (_hwndSource.Handle != IntPtr.Zero)
        {
            Win32Interop.UnregisterHotKey(_hwndSource.Handle, HotkeyToggleAmharicId);
            Win32Interop.UnregisterHotKey(_hwndSource.Handle, HotkeyToggleUnicodeId);
        }

        _hwndSource.RemoveHook(WndProc);
        _hwndSource.Dispose();
    }
}
