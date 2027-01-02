using RedmiBookButton.Core.Configuration;

namespace RedmiBookButton.Core.Modes;

public sealed record ModeSwitchResult(bool Applied, bool Persisted, ModeProfile ActiveMode, string? Warning);

public sealed class ModeCoordinator
{
    private readonly ModeManager _modeManager;
    private readonly SettingsStore _settingsStore;
    private readonly string _settingsPath;
    private AppSettings _settings;
    private bool _requiresExplicitSave;

    public ModeCoordinator(
        ModeManager modeManager,
        SettingsStore settingsStore,
        AppSettings settings,
        string settingsPath,
        bool requiresExplicitSave = false)
    {
        _modeManager = modeManager ?? throw new ArgumentNullException(nameof(modeManager));
        _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        ArgumentException.ThrowIfNullOrWhiteSpace(settingsPath);
        _settingsPath = settingsPath;
        _requiresExplicitSave = requiresExplicitSave;
    }

    public ModeProfile ActiveMode => _modeManager.ActiveMode;

    public ModeSwitchResult ApplyStartupMode()
    {
        var result = _modeManager.SelectMode(_settings.ActiveModeId);
        if (!result.Applied)
        {
            return new ModeSwitchResult(false, false, result.ActiveMode, result.Error);
        }

        return new ModeSwitchResult(true, false, result.ActiveMode, null);
    }

    public ModeSwitchResult SelectMode(string modeId) => PersistAppliedMode(_modeManager.SelectMode(modeId));

    public ModeSwitchResult CycleNextMode() => PersistAppliedMode(_modeManager.CycleNext());

    public ModeSwitchResult UpdateSettingsAfterExplicitSave(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var validationErrors = SettingsValidator.Validate(settings);
        if (validationErrors.Count != 0)
        {
            return new ModeSwitchResult(false, false, ActiveMode, string.Join(" ", validationErrors));
        }

        var applyResult = _modeManager.UpdateSettings(settings);
        if (!applyResult.Applied)
        {
            return new ModeSwitchResult(false, false, applyResult.ActiveMode, applyResult.Error);
        }

        _settings = settings with { ActiveModeId = applyResult.ActiveMode.Id };
        try
        {
            _settingsStore.SaveAtomic(_settingsPath, _settings);
            _requiresExplicitSave = false;
            return new ModeSwitchResult(true, true, applyResult.ActiveMode, null);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _requiresExplicitSave = true;
            return new ModeSwitchResult(
                true,
                false,
                applyResult.ActiveMode,
                $"设置已在本次会话应用，但未能保存：{exception.Message}");
        }
    }

    private ModeSwitchResult PersistAppliedMode(ModeApplyResult applyResult)
    {
        if (!applyResult.Applied)
        {
            return new ModeSwitchResult(false, false, applyResult.ActiveMode, applyResult.Error);
        }

        _settings = _settings with { ActiveModeId = applyResult.ActiveMode.Id };
        if (_requiresExplicitSave)
        {
            return new ModeSwitchResult(
                true,
                false,
                applyResult.ActiveMode,
                "模式已在本次会话切换，但损坏或不兼容的配置需要在设置页明确保存后才会写入磁盘。");
        }

        try
        {
            _settingsStore.SaveAtomic(_settingsPath, _settings);
            return new ModeSwitchResult(true, true, applyResult.ActiveMode, null);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return new ModeSwitchResult(
                true,
                false,
                applyResult.ActiveMode,
                $"模式已在本次会话切换，但未能保存：{exception.Message}");
        }
    }
}
