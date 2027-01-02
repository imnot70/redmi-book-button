using System.Text;
using RedmiBookButton.Core.Modes;

namespace RedmiBookButton.App.Tray;

public sealed record TrayModePresentation(bool IsCustomMode, string IconFileName, string ToolTipText)
{
    public const string ActiveIconFileName = "active.ico";
    public const string InactiveIconFileName = "inactive.ico";

    private const int ToolTipTextLimit = 63;

    public static TrayModePresentation FromMode(ModeProfile mode)
    {
        ArgumentNullException.ThrowIfNull(mode);

        var isCustomMode = !string.Equals(mode.Id, ModeProfile.DefaultId, StringComparison.OrdinalIgnoreCase);
        var modeName = isCustomMode ? mode.Name : ModeProfile.DefaultName;
        var toolTipText = $"键盘映射 - {modeName}";

        return new TrayModePresentation(
            isCustomMode,
            isCustomMode ? ActiveIconFileName : InactiveIconFileName,
            LimitToolTipText(toolTipText));
    }

    private static string LimitToolTipText(string text)
    {
        if (text.Length <= ToolTipTextLimit)
        {
            return text;
        }

        var length = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            if (length + rune.Utf16SequenceLength > ToolTipTextLimit)
            {
                break;
            }

            length += rune.Utf16SequenceLength;
        }

        return text[..length];
    }
}
