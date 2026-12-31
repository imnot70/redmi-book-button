using RedmiBookButton.Core.Configuration;
using RedmiBookButton.Core.Input;
using RedmiBookButton.Core.Modes;
using Xunit;

namespace RedmiBookButton.Core.Tests.Modes;

public sealed class ModeManagerTests
{
    [Fact]
    public void CycleNextTraversesDefaultAndWraps()
    {
        var settings = CreateSettings(includeUserModes: true);
        var handler = new RecordingFeatureHandler();
        var manager = new ModeManager(settings, new[] { handler });

        Assert.Equal("default", manager.ActiveMode.Id);
        Assert.Equal("profile-1", manager.CycleNext().ActiveMode.Id);
        Assert.Equal("profile-2", manager.CycleNext().ActiveMode.Id);
        Assert.Equal("default", manager.CycleNext().ActiveMode.Id);
    }

    [Fact]
    public void NoAlternativeModeDoesNotInventAProfile()
    {
        var settings = CreateSettings(includeUserModes: false);
        var handler = new RecordingFeatureHandler();
        var manager = new ModeManager(settings, new[] { handler });

        var result = manager.CycleNext();

        Assert.False(result.Applied);
        Assert.Equal("default", manager.ActiveMode.Id);
        Assert.Empty(handler.AppliedModeIds);
    }

    [Fact]
    public void FailedFeatureApplyKeepsPreviousMode()
    {
        var settings = CreateSettings(includeUserModes: true);
        var handler = new RecordingFeatureHandler(failOnModeId: "profile-1");
        var manager = new ModeManager(settings, new[] { handler });

        var result = manager.CycleNext();

        Assert.False(result.Applied);
        Assert.Equal("default", result.ActiveMode.Id);
        Assert.Equal(new[] { "profile-1", "default" }, handler.AppliedModeIds);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public void UpdateSettingsMakesNewProfilesAvailableToCycle()
    {
        var handler = new RecordingFeatureHandler();
        var manager = new ModeManager(CreateSettings(includeUserModes: false), new[] { handler });

        var result = manager.UpdateSettings(CreateSettings(includeUserModes: true));

        Assert.True(result.Applied);
        Assert.Equal("default", result.ActiveMode.Id);
        Assert.Equal("profile-1", manager.CycleNext().ActiveMode.Id);
    }

    [Fact]
    public void UpdateSettingsReappliesEditedActiveProfile()
    {
        var settings = CreateSettings(includeUserModes: true);
        var handler = new RecordingFeatureHandler();
        var manager = new ModeManager(settings, new[] { handler });
        manager.SelectMode("profile-1");
        handler.AppliedModes.Clear();
        handler.AppliedModeIds.Clear();

        var mapping = new KeyMapping(new KeyStroke(0x14, 0x3A, false), new KeyStroke(0xA2, 0x1D, false));
        var editedProfile = settings.Modes[1] with
        {
            Features = new ModeFeatureSettings(new KeyboardMappingSettings(new[] { mapping }))
        };
        var editedSettings = settings with
        {
            ActiveModeId = "profile-1",
            Modes = new[] { settings.Modes[0], editedProfile, settings.Modes[2] }
        };

        var result = manager.UpdateSettings(editedSettings);

        Assert.True(result.Applied);
        Assert.Equal("profile-1", manager.ActiveMode.Id);
        Assert.Equal(new[] { mapping }, handler.AppliedModes[^1].Features.KeyboardMapping.Mappings);
    }

    internal static AppSettings CreateSettings(bool includeUserModes)
    {
        var defaults = AppSettingsDefaults.Create();
        if (!includeUserModes)
        {
            return defaults;
        }

        var emptyKeyboard = new KeyboardMappingSettings(Array.Empty<KeyMapping>());
        var profile1 = new ModeProfile("profile-1", "Profile 1", new ModeFeatureSettings(emptyKeyboard));
        var profile2 = new ModeProfile("profile-2", "Profile 2", new ModeFeatureSettings(emptyKeyboard));
        return defaults with { Modes = new[] { defaults.Modes[0], profile1, profile2 } };
    }

    internal sealed class RecordingFeatureHandler(string? failOnModeId = null) : IModeFeatureHandler
    {
        public string FeatureId => "test";

        public List<string> AppliedModeIds { get; } = [];
        public List<ModeProfile> AppliedModes { get; } = [];

        public IReadOnlyList<string> Validate(ModeProfile mode) => Array.Empty<string>();

        public ModeFeatureResult Apply(ModeProfile mode)
        {
            AppliedModeIds.Add(mode.Id);
            AppliedModes.Add(mode);
            return string.Equals(mode.Id, failOnModeId, StringComparison.Ordinal)
                ? new ModeFeatureResult(false, "test failure")
                : new ModeFeatureResult(true, null);
        }
    }
}
