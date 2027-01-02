using RedmiBookButton.Core.Configuration;
using Xunit;

namespace RedmiBookButton.Core.Tests.Configuration;

public sealed class AppSettingsDefaultsTests
{
    [Fact]
    public void CreatesOnlyUnmappedDefaultMode()
    {
        var settings = AppSettingsDefaults.Create();

        Assert.Equal(2, settings.SchemaVersion);
        Assert.Equal("default", settings.ActiveModeId);
        Assert.Equal(ShortPressAction.CycleModes, settings.ShortPressAction);
        Assert.Null(settings.ApplicationLaunch);
        Assert.Equal(800, settings.LongPressThresholdMs);
        Assert.Equal(1200, settings.OverlayDurationMs);

        var mode = Assert.Single(settings.Modes);
        Assert.Equal("default", mode.Id);
        Assert.Equal("默认（无映射）", mode.Name);
        Assert.Empty(mode.Features.KeyboardMapping.Mappings);
    }
}
