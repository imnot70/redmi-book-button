using RedmiBookButton.Core.Configuration;
using RedmiBookButton.Core.Input;
using RedmiBookButton.Core.Modes;
using Xunit;

namespace RedmiBookButton.Core.Tests.Modes;

public sealed class SettingsValidatorTests
{
    [Fact]
    public void RequiresUniqueModeIdsAndDefaultMode()
    {
        var defaults = AppSettingsDefaults.Create();
        var defaultMode = Assert.Single(defaults.Modes);
        var duplicateId = defaults with
        {
            Modes = new[] { defaultMode, defaultMode with { Name = "Duplicate" } }
        };
        var missingDefault = defaults with
        {
            ActiveModeId = "other",
            Modes = new[]
            {
                new ModeProfile("other", "Other", new ModeFeatureSettings(new KeyboardMappingSettings(Array.Empty<KeyMapping>())))
            }
        };

        Assert.NotEmpty(SettingsValidator.Validate(duplicateId));
        Assert.NotEmpty(SettingsValidator.Validate(missingDefault));
    }

    [Fact]
    public void RejectsEditedDefaultMode()
    {
        var defaults = AppSettingsDefaults.Create();
        var defaultMode = Assert.Single(defaults.Modes);
        var editedDefault = defaults with
        {
            Modes = new[] { defaultMode with { Name = "Renamed default" } }
        };

        Assert.NotEmpty(SettingsValidator.Validate(editedDefault));
    }

    [Fact]
    public void RejectsDuplicateSourceKeyWithinMode()
    {
        var defaults = AppSettingsDefaults.Create();
        var defaultMode = Assert.Single(defaults.Modes);
        var source = new KeyStroke(0x14, 0x3A, false);
        var target = new KeyStroke(0xA2, 0x1D, false);
        var mode = new ModeProfile(
            "duplicate-source",
            "Duplicate source",
            new ModeFeatureSettings(new KeyboardMappingSettings(new[]
            {
                new KeyMapping(source, target),
                new KeyMapping(source, new KeyStroke(0xA3, 0x1D, true))
            })));
        var settings = defaults with
        {
            Modes = new[] { defaultMode, mode }
        };

        Assert.NotEmpty(SettingsValidator.Validate(settings));
    }

    [Fact]
    public void RejectsPhysicalSelfMappingWithDifferentVirtualKey()
    {
        var defaults = AppSettingsDefaults.Create();
        var defaultMode = Assert.Single(defaults.Modes);
        var mode = new ModeProfile(
            "physical-self",
            "Physical self",
            new ModeFeatureSettings(new KeyboardMappingSettings(new[]
            {
                new KeyMapping(new KeyStroke(0x41, 0x1E, false), new KeyStroke(0x51, 0x1E, false))
            })));
        var settings = defaults with
        {
            Modes = new[] { defaultMode, mode }
        };

        Assert.NotEmpty(SettingsValidator.Validate(settings));
    }

    [Fact]
    public void AllowsDifferentSourcesToShareTarget()
    {
        var defaults = AppSettingsDefaults.Create();
        var defaultMode = Assert.Single(defaults.Modes);
        var target = new KeyStroke(0xA2, 0x1D, false);
        var mode = new ModeProfile(
            "shared-target",
            "Shared target",
            new ModeFeatureSettings(new KeyboardMappingSettings(new[]
            {
                new KeyMapping(new KeyStroke(0x14, 0x3A, false), target),
                new KeyMapping(new KeyStroke(0xA3, 0x1D, true), target)
            })));
        var settings = defaults with
        {
            Modes = new[] { defaultMode, mode }
        };

        Assert.Empty(SettingsValidator.Validate(settings));
    }

    [Fact]
    public void RejectsLaunchActionWithoutApplicationTarget()
    {
        var settings = AppSettingsDefaults.Create() with
        {
            ShortPressAction = ShortPressAction.LaunchApplication
        };

        var errors = SettingsValidator.Validate(settings);

        Assert.Contains(errors, error => error.Contains("启动目标", StringComparison.Ordinal));
    }

    [Fact]
    public void AllowsLaunchActionWithMissingFilePath()
    {
        var settings = AppSettingsDefaults.Create() with
        {
            ShortPressAction = ShortPressAction.LaunchApplication,
            ApplicationLaunch = new ApplicationLaunchSettings(
                Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "missing.exe"),
                ApplicationLaunchTargetKind.Executable)
        };

        Assert.Empty(SettingsValidator.Validate(settings));
    }

    [Fact]
    public void RejectsLaunchActionWithRelativeTargetPath()
    {
        var settings = AppSettingsDefaults.Create() with
        {
            ShortPressAction = ShortPressAction.LaunchApplication,
            ApplicationLaunch = new ApplicationLaunchSettings(
                "relative-app.exe",
                ApplicationLaunchTargetKind.Executable)
        };

        var errors = SettingsValidator.Validate(settings);

        Assert.Contains(errors, error => error.Contains("绝对路径", StringComparison.Ordinal));
    }

    [Fact]
    public void RejectsLaunchActionWithUndefinedTargetKind()
    {
        var settings = AppSettingsDefaults.Create() with
        {
            ShortPressAction = ShortPressAction.LaunchApplication,
            ApplicationLaunch = new ApplicationLaunchSettings(
                "C:\\Programs\\app.exe",
                (ApplicationLaunchTargetKind)999)
        };

        var errors = SettingsValidator.Validate(settings);

        Assert.Contains(errors, error => error.Contains("目标类型", StringComparison.Ordinal));
    }
}
