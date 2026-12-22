using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using AmharicKeyboard.App.Native;
using AmharicKeyboard.Core.Engine;
using AmharicKeyboard.Core.Models;

namespace AmharicKeyboard.App.Services;

/// <summary>
/// Installs a low-level global keyboard hook (WH_KEYBOARD_LL) plus mouse/focus reset hooks
/// and translates active keystrokes through <see cref="PhoneticStateMachine"/>.
/// </summary>
public sealed class GlobalKeyboardHookService : IDisposable
{
    private readonly PhoneticStateMachine _stateMachine;
    private readonly TextInjector _injector;

    // Keep delegate references alive for the lifetime of the hooks.
    private readonly Win32Interop.LowLevelProc _keyboardProc;
    private readonly Win32Interop.LowLevelProc _mouseProc;
    private readonly Win32Interop.WinEventDelegate _winEventProc;

    private IntPtr _keyboardHookHandle;
    private IntPtr _mouseHookHandle;
    private IntPtr _winEventHookHandle;
    private bool _disposed;

    public GlobalKeyboardHookService(PhoneticStateMachine stateMachine, TextInjector injector)
    {
        _stateMachine = stateMachine;
        _injector = injector;
        _keyboardProc = KeyboardHookCallback;
        _mouseProc = MouseHookCallback;
        _winEventProc = ForegroundChangedCallback;
    }

    public void Start()
    {
        if (_keyboardHookHandle != IntPtr.Zero)
            return;

        using var process = Process.GetCurrentProcess();
        using var module = process.MainModule;
        IntPtr hModule = Win32Interop.GetModuleHandle(module?.ModuleName);

        _keyboardHookHandle = Win32Interop.SetWindowsHookEx(
            Win32Interop.WH_KEYBOARD_LL, _keyboardProc, hModule, 0);

        if (_keyboardHookHandle == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to install global keyboard hook.");

        _mouseHookHandle = Win32Interop.SetWindowsHookEx(
            Win32Interop.WH_MOUSE_LL, _mouseProc, hModule, 0);

        _winEventHookHandle = Win32Interop.SetWinEventHook(
            Win32Interop.EVENT_SYSTEM_FOREGROUND,
            Win32Interop.EVENT_SYSTEM_FOREGROUND,
            IntPtr.Zero,
            _winEventProc,
            0, 0,
            Win32Interop.WINEVENT_OUTOFCONTEXT);
    }

    private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int msg = wParam.ToInt32();
            if (msg == Win32Interop.WM_KEYDOWN || msg == Win32Interop.WM_SYSKEYDOWN)
            {
                var kbd = Marshal.PtrToStructure<Win32Interop.KBDLLHOOKSTRUCT>(lParam);

                // Never intercept events injected by our own TextInjector.
                if (kbd.dwExtraInfo == Win32Interop.InjectedExtraInfo)
                    return Win32Interop.CallNextHookEx(_keyboardHookHandle, nCode, wParam, lParam);

                if (_stateMachine.Mode == KeyboardMode.English)
                    return Win32Interop.CallNextHookEx(_keyboardHookHandle, nCode, wParam, lParam);

                // Let Ctrl / Alt / Win shortcuts pass through untouched, and reset pending syllable state.
                if (IsModifierDown())
                {
                    _stateMachine.Reset();
                    return Win32Interop.CallNextHookEx(_keyboardHookHandle, nCode, wParam, lParam);
                }

                // Reset state on editing/navigation keys (Backspace, Enter, Arrows, Tab, Esc, Delete).
                if (IsStateResetKey((int)kbd.vkCode))
                {
                    _stateMachine.Reset();
                    return Win32Interop.CallNextHookEx(_keyboardHookHandle, nCode, wParam, lParam);
                }

                if (TryTranslateKey(kbd.vkCode, kbd.scanCode, out char ch))
                {
                    var action = _stateMachine.ProcessKey(ch);
                    if (action.Handled)
                    {
                        _injector.SendReplacement(action.Backspaces, action.OutputText);
                        return (IntPtr)1;
                    }
                }
            }
        }

        return Win32Interop.CallNextHookEx(_keyboardHookHandle, nCode, wParam, lParam);
    }

    private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int msg = wParam.ToInt32();
            if (msg is Win32Interop.WM_LBUTTONDOWN or Win32Interop.WM_RBUTTONDOWN or Win32Interop.WM_MBUTTONDOWN)
            {
                _stateMachine.Reset();
            }
        }

        return Win32Interop.CallNextHookEx(_mouseHookHandle, nCode, wParam, lParam);
    }

    private void ForegroundChangedCallback(
        IntPtr hWinEventHook, uint eventType, IntPtr hwnd,
        int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
    {
        _stateMachine.Reset();
    }

    private static bool IsModifierDown()
    {
        return (Win32Interop.GetKeyState(Win32Interop.VK_CONTROL) & 0x8000) != 0
            || (Win32Interop.GetKeyState(Win32Interop.VK_MENU) & 0x8000) != 0
            || (Win32Interop.GetKeyState(Win32Interop.VK_LWIN) & 0x8000) != 0
            || (Win32Interop.GetKeyState(Win32Interop.VK_RWIN) & 0x8000) != 0;
    }

    private static bool IsStateResetKey(int vkCode)
    {
        return vkCode is Win32Interop.VK_BACK
            or Win32Interop.VK_TAB
            or Win32Interop.VK_RETURN
            or Win32Interop.VK_ESCAPE
            or Win32Interop.VK_PRIOR
            or Win32Interop.VK_NEXT
            or Win32Interop.VK_END
            or Win32Interop.VK_HOME
            or Win32Interop.VK_LEFT
            or Win32Interop.VK_UP
            or Win32Interop.VK_RIGHT
            or Win32Interop.VK_DOWN
            or Win32Interop.VK_DELETE;
    }

    private static bool TryTranslateKey(uint vkCode, uint scanCode, out char ch)
    {
        ch = '\0';

        byte[] keyState = new byte[256];
        if ((Win32Interop.GetKeyState(Win32Interop.VK_SHIFT) & 0x8000) != 0)
            keyState[Win32Interop.VK_SHIFT] = 0x80;
        if ((Win32Interop.GetKeyState(Win32Interop.VK_CAPITAL) & 0x0001) != 0)
            keyState[Win32Interop.VK_CAPITAL] = 0x01;

        IntPtr foreground = Win32Interop.GetForegroundWindow();
        uint threadId = foreground != IntPtr.Zero
            ? Win32Interop.GetWindowThreadProcessId(foreground, out _)
            : 0;
        IntPtr layout = Win32Interop.GetKeyboardLayout(threadId);

        var buffer = new StringBuilder(8);
        // Bit 2 (0x0004) prevents ToUnicodeEx from mutating OS dead-key state on Windows 10+.
        int result = Win32Interop.ToUnicodeEx(vkCode, scanCode, keyState, buffer, buffer.Capacity, 0x0004, layout);
        if (result == 1 && buffer.Length == 1)
        {
            ch = buffer[0];
            return !char.IsControl(ch);
        }

        return false;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        if (_keyboardHookHandle != IntPtr.Zero)
        {
            Win32Interop.UnhookWindowsHookEx(_keyboardHookHandle);
            _keyboardHookHandle = IntPtr.Zero;
        }

        if (_mouseHookHandle != IntPtr.Zero)
        {
            Win32Interop.UnhookWindowsHookEx(_mouseHookHandle);
            _mouseHookHandle = IntPtr.Zero;
        }

        if (_winEventHookHandle != IntPtr.Zero)
        {
            Win32Interop.UnhookWinEvent(_winEventHookHandle);
            _winEventHookHandle = IntPtr.Zero;
        }
    }
}
