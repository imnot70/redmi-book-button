using RedmiBookButton.Core.Modes;

namespace RedmiBookButton.Core.Configuration;

public enum ShortPressAction
{
    None,
    CycleModes,
    LaunchApplication
}

public sealed record AppSettings(
    int SchemaVersion,
    string ActiveModeId,
    ShortPressAction ShortPressAction,
    int LongPressThresholdMs,
    int OverlayDurationMs,
    IReadOnlyList<ModeProfile> Modes,
    ApplicationLaunchSettings? ApplicationLaunch = null);

public static class AppSettingsDefaults
{
    public const int CurrentSchemaVersion = 2;
    public const int DefaultLongPressThresholdMs = 800;
    public const int DefaultOverlayDurationMs = 1200;

    public static AppSettings Create()
    {
        var defaultMode = new ModeProfile(
            ModeProfile.DefaultId,
            ModeProfile.DefaultName,
            new ModeFeatureSettings(new KeyboardMappingSettings(Array.Empty<Core.Input.KeyMapping>())));

        return new AppSettings(
            CurrentSchemaVersion,
            ModeProfile.DefaultId,
            ShortPressAction.CycleModes,
            DefaultLongPressThresholdMs,
            DefaultOverlayDurationMs,
            new[] { defaultMode });
    }
}
