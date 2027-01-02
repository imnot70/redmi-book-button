using RedmiBookButton.App.Tray;
using RedmiBookButton.Core.Configuration;
using RedmiBookButton.Core.Input;
using RedmiBookButton.Core.Modes;
using Xunit;

namespace RedmiBookButton.App.Tests.Tray;

public sealed class TrayModePresentationTests
{
    [Fact]
    public void DefaultModeUsesInactiveIconAndDescriptiveTooltip()
    {
        var mode = new ModeProfile(
            ModeProfile.DefaultId,
            ModeProfile.DefaultName,
            new ModeFeatureSettings(new KeyboardMappingSettings(Array.Empty<KeyMapping>())));

        var presentation = TrayModePresentation.FromMode(mode);

        Assert.False(presentation.IsCustomMode);
        Assert.Equal("inactive.ico", presentation.IconFileName);
        Assert.Equal("键盘映射 - 默认（无映射）", presentation.ToolTipText);
    }

    [Fact]
    public void CustomModeUsesActiveIconAndShowsModeName()
    {
        var mode = new ModeProfile(
            "mode-1",
            "模式1",
            new ModeFeatureSettings(new KeyboardMappingSettings(Array.Empty<KeyMapping>())));

        var presentation = TrayModePresentation.FromMode(mode);

        Assert.True(presentation.IsCustomMode);
        Assert.Equal("active.ico", presentation.IconFileName);
        Assert.Equal("键盘映射 - 模式1", presentation.ToolTipText);
    }

    [Fact]
    public void TooltipIsLimitedToWindowsNotifyIconLength()
    {
        var mode = new ModeProfile(
            "mode-long",
            new string('模', 100),
            new ModeFeatureSettings(new KeyboardMappingSettings(Array.Empty<KeyMapping>())));

        var presentation = TrayModePresentation.FromMode(mode);

        Assert.True(presentation.ToolTipText.Length <= 63);
        Assert.StartsWith("键盘映射 - ", presentation.ToolTipText);
    }
}
