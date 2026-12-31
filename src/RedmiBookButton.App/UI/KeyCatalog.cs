using System.Runtime.InteropServices;
using System.Windows.Forms;
using RedmiBookButton.Core.Input;

namespace RedmiBookButton.App.UI;

public sealed record KeyOption(string Name, KeyStroke Key);

public static class KeyCatalog
{
    private const uint MapVirtualKeyToScanCodeEx = 4;

    private static readonly IReadOnlyList<KeyOption> Options = Build();

    public static IReadOnlyList<KeyOption> GetAll() => Options;

    public static KeyOption? Find(KeyStroke key) =>
        Options.FirstOrDefault(option => option.Key.MatchesSource(key));

    private static IReadOnlyList<KeyOption> Build()
    {
        var keys = new List<(Keys Key, string Name)>
        {
            (Keys.Escape, "Esc"),
            (Keys.Back, "Backspace"),
            (Keys.Tab, "Tab"),
            (Keys.Enter, "Enter"),
            (Keys.Space, "Space"),
            (Keys.CapsLock, "Caps Lock"),
            (Keys.NumLock, "Num Lock"),
            (Keys.Scroll, "Scroll Lock"),
            (Keys.PrintScreen, "Print Screen"),
            (Keys.Insert, "Insert"),
            (Keys.Delete, "Delete"),
            (Keys.Home, "Home"),
            (Keys.End, "End"),
            (Keys.PageUp, "Page Up"),
            (Keys.PageDown, "Page Down"),
            (Keys.Left, "Left"),
            (Keys.Right, "Right"),
            (Keys.Up, "Up"),
            (Keys.Down, "Down"),
            (Keys.LShiftKey, "Left Shift"),
            (Keys.RShiftKey, "Right Shift"),
            (Keys.LControlKey, "Left Ctrl"),
            (Keys.RControlKey, "Right Ctrl"),
            (Keys.LMenu, "Left Alt"),
            (Keys.RMenu, "Right Alt"),
            (Keys.LWin, "Left Win"),
            (Keys.RWin, "Right Win"),
            (Keys.Apps, "Apps"),
            (Keys.Multiply, "Numpad *"),
            (Keys.Add, "Numpad +"),
            (Keys.Subtract, "Numpad -"),
            (Keys.Decimal, "Numpad ."),
            (Keys.Divide, "Numpad /"),
            (Keys.OemSemicolon, "OEM ;"),
            (Keys.Oemplus, "OEM +"),
            (Keys.Oemcomma, "OEM ,"),
            (Keys.OemMinus, "OEM -"),
            (Keys.OemPeriod, "OEM ."),
            (Keys.OemQuestion, "OEM /"),
            (Keys.Oemtilde, "OEM `"),
            (Keys.OemOpenBrackets, "OEM ["),
            (Keys.OemPipe, "OEM \\"),
            (Keys.OemCloseBrackets, "OEM ]"),
            (Keys.OemQuotes, "OEM '"),
            (Keys.OemBackslash, "OEM \\"),
            (Keys.Oem102, "OEM 102")
        };

        for (var key = Keys.D0; key <= Keys.D9; key++)
        {
            keys.Add((key, key.ToString()));
        }

        for (var key = Keys.A; key <= Keys.Z; key++)
        {
            keys.Add((key, key.ToString()));
        }

        for (var key = Keys.NumPad0; key <= Keys.NumPad9; key++)
        {
            keys.Add((key, $"Numpad {key - Keys.NumPad0}"));
        }

        for (var key = Keys.F1; key <= Keys.F24; key++)
        {
            keys.Add((key, key.ToString()));
        }

        var keyboardLayout = GetKeyboardLayout(0);
        var options = new List<KeyOption>();
        foreach (var (key, name) in keys)
        {
            var mapped = MapVirtualKeyEx((uint)key, MapVirtualKeyToScanCodeEx, keyboardLayout);
            var scanCode = (ushort)(mapped & 0xFF);
            if (scanCode == 0)
            {
                continue;
            }

            var prefix = (mapped >> 8) & 0xFF;
            var isExtended = prefix is 0xE0 or 0xE1;
            var keyStroke = new KeyStroke((ushort)key, scanCode, isExtended);
            var existingIndex = options.FindIndex(option => option.Key.MatchesSource(keyStroke));
            if (existingIndex >= 0)
            {
                var existing = options[existingIndex];
                if (!existing.Name.Contains(name, StringComparison.Ordinal))
                {
                    options[existingIndex] = existing with { Name = $"{existing.Name} / {name}" };
                }

                continue;
            }

            options.Add(new KeyOption(name, keyStroke));
        }

        return options.AsReadOnly();
    }

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKeyEx(uint code, uint mapType, IntPtr keyboardLayout);

    [DllImport("user32.dll")]
    private static extern IntPtr GetKeyboardLayout(uint threadId);
}
