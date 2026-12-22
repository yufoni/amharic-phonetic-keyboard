using System.Runtime.InteropServices;
using AmharicKeyboard.App.Native;

namespace AmharicKeyboard.App.Services;

/// <summary>
/// Sends atomic backspace and Unicode character injection batches via Win32 SendInput.
/// </summary>
public sealed class TextInjector
{
    private readonly ushort _backspaceScanCode;

    public TextInjector()
    {
        _backspaceScanCode = (ushort)Win32Interop.MapVirtualKey(Win32Interop.VK_BACK, 0);
    }

    public void SendReplacement(int backspaces, string text)
    {
        if (backspaces <= 0 && string.IsNullOrEmpty(text))
            return;

        int totalEvents = (backspaces + text.Length) * 2;
        var inputs = new Win32Interop.INPUT[totalEvents];
        int index = 0;

        for (int i = 0; i < backspaces; i++)
        {
            inputs[index++] = CreateVirtualKeyInput(Win32Interop.VK_BACK, _backspaceScanCode, isKeyUp: false);
            inputs[index++] = CreateVirtualKeyInput(Win32Interop.VK_BACK, _backspaceScanCode, isKeyUp: true);
        }

        foreach (char ch in text)
        {
            inputs[index++] = CreateUnicodeInput(ch, isKeyUp: false);
            inputs[index++] = CreateUnicodeInput(ch, isKeyUp: true);
        }

        _ = Win32Interop.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Win32Interop.INPUT>());
    }

    private static Win32Interop.INPUT CreateVirtualKeyInput(ushort vk, ushort scanCode, bool isKeyUp)
    {
        return new Win32Interop.INPUT
        {
            type = Win32Interop.INPUT_KEYBOARD,
            u = new Win32Interop.INPUTUNION
            {
                ki = new Win32Interop.KEYBDINPUT
                {
                    wVk = vk,
                    wScan = scanCode,
                    dwFlags = isKeyUp ? Win32Interop.KEYEVENTF_KEYUP : 0,
                    time = 0,
                    dwExtraInfo = Win32Interop.InjectedExtraInfo
                }
            }
        };
    }

    private static Win32Interop.INPUT CreateUnicodeInput(char ch, bool isKeyUp)
    {
        return new Win32Interop.INPUT
        {
            type = Win32Interop.INPUT_KEYBOARD,
            u = new Win32Interop.INPUTUNION
            {
                ki = new Win32Interop.KEYBDINPUT
                {
                    wVk = 0,
                    wScan = ch,
                    dwFlags = Win32Interop.KEYEVENTF_UNICODE | (isKeyUp ? Win32Interop.KEYEVENTF_KEYUP : 0),
                    time = 0,
                    dwExtraInfo = Win32Interop.InjectedExtraInfo
                }
            }
        };
    }
}
