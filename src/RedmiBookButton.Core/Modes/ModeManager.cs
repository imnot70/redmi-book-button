using RedmiBookButton.Core.Configuration;

namespace RedmiBookButton.Core.Modes;

public sealed record ModeApplyResult(bool Applied, ModeProfile ActiveMode, string? Error);

public sealed class ModeManager
{
    private IReadOnlyList<ModeProfile> _modes;
    private readonly IReadOnlyList<IModeFeatureHandler> _featureHandlers;

    public ModeManager(AppSettings settings, IReadOnlyList<IModeFeatureHandler> featureHandlers)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(featureHandlers);

        var errors = SettingsValidator.Validate(settings);
        if (errors.Count != 0)
        {
            throw new ArgumentException(string.Join(" ", errors), nameof(settings));
        }

        _modes = settings.Modes;
        _featureHandlers = featureHandlers;
        ActiveMode = _modes.Single(mode => string.Equals(mode.Id, settings.ActiveModeId, StringComparison.OrdinalIgnoreCase));
    }

    public ModeProfile ActiveMode { get; private set; }

    public ModeApplyResult UpdateSettings(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var errors = SettingsValidator.Validate(settings);
        if (errors.Count != 0)
        {
            return new ModeApplyResult(false, ActiveMode, string.Join(" ", errors));
        }

        var target = settings.Modes.First(mode =>
            string.Equals(mode.Id, settings.ActiveModeId, StringComparison.OrdinalIgnoreCase));
        var result = ApplyTarget(target);
        if (result.Applied)
        {
            _modes = settings.Modes;
        }

        return result;
    }

    public ModeApplyResult SelectMode(string modeId)
    {
        var target = _modes.FirstOrDefault(mode => string.Equals(mode.Id, modeId, StringComparison.OrdinalIgnoreCase));
        if (target is null)
        {
            return new ModeApplyResult(false, ActiveMode, $"找不到模式：{modeId}");
        }

        return ApplyTarget(target);
    }

    private ModeApplyResult ApplyTarget(ModeProfile target)
    {
        var validationErrors = _featureHandlers
            .SelectMany(handler => handler.Validate(target))
            .ToArray();
        if (validationErrors.Length != 0)
        {
            return new ModeApplyResult(false, ActiveMode, string.Join(" ", validationErrors));
        }

        var previous = ActiveMode;
        foreach (var handler in _featureHandlers)
        {
            ModeFeatureResult result;
            try
            {
                result = handler.Apply(target);
            }
            catch (Exception exception)
            {
                result = new ModeFeatureResult(false, exception.Message);
            }

            if (result.Succeeded)
            {
                continue;
            }

            var rollbackErrors = RestoreMode(previous);
            var error = $"{handler.FeatureId} 应用失败：{result.Message ?? "未知错误"}";
            if (rollbackErrors.Count != 0)
            {
                error += $"；恢复旧模式失败：{string.Join(" ", rollbackErrors)}";
            }

            return new ModeApplyResult(false, previous, error);
        }

        ActiveMode = target;
        return new ModeApplyResult(true, ActiveMode, null);
    }

    public ModeApplyResult CycleNext()
    {
        if (_modes.Count <= 1)
        {
            return new ModeApplyResult(false, ActiveMode, "当前只有默认模式，没有可切换的模式。");
        }

        var currentIndex = -1;
        for (var index = 0; index < _modes.Count; index++)
        {
            if (string.Equals(_modes[index].Id, ActiveMode.Id, StringComparison.OrdinalIgnoreCase))
            {
                currentIndex = index;
                break;
            }
        }

        if (currentIndex < 0)
        {
            return new ModeApplyResult(false, ActiveMode, "活动模式不在配置列表中。");
        }

        var next = _modes[(currentIndex + 1) % _modes.Count];
        return SelectMode(next.Id);
    }

    private IReadOnlyList<string> RestoreMode(ModeProfile previous)
    {
        var errors = new List<string>();
        foreach (var handler in _featureHandlers)
        {
            try
            {
                var result = handler.Apply(previous);
                if (!result.Succeeded)
                {
                    errors.Add($"{handler.FeatureId}: {result.Message ?? "未知错误"}");
                }
            }
            catch (Exception exception)
            {
                errors.Add($"{handler.FeatureId}: {exception.Message}");
            }
        }

        return errors;
    }
}
