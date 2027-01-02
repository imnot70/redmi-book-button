using RedmiBookButton.Core.Modes;

namespace RedmiBookButton.Core.Configuration;

public static class SettingsValidator
{
    public static IReadOnlyList<string> Validate(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var errors = new List<string>();
        if (settings.SchemaVersion != AppSettingsDefaults.CurrentSchemaVersion)
        {
            errors.Add("配置版本不受支持。");
        }

        if (settings.LongPressThresholdMs <= 0)
        {
            errors.Add("长按阈值必须大于零。");
        }

        if (settings.OverlayDurationMs <= 0)
        {
            errors.Add("OSD 显示时长必须大于零。");
        }

        if (settings.Modes is null || settings.Modes.Count == 0)
        {
            errors.Add("至少需要一个模式。");
            return errors;
        }

        var modeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var mode in settings.Modes)
        {
            if (mode is null || string.IsNullOrWhiteSpace(mode.Id))
            {
                errors.Add("模式 ID 不能为空。");
                continue;
            }

            if (!modeIds.Add(mode.Id))
            {
                errors.Add($"模式 ID 重复：{mode.Id}");
            }

            if (string.IsNullOrWhiteSpace(mode.Name))
            {
                errors.Add($"模式名称不能为空：{mode.Id}");
            }

            ValidateMappings(mode, errors);
        }

        var defaultMode = settings.Modes.FirstOrDefault(mode =>
            string.Equals(mode?.Id, ModeProfile.DefaultId, StringComparison.OrdinalIgnoreCase));

        if (defaultMode is null)
        {
            errors.Add("必须包含内置默认模式。");
        }
        else
        {
            if (!string.Equals(defaultMode.Name, ModeProfile.DefaultName, StringComparison.Ordinal))
            {
                errors.Add("内置默认模式名称不能修改。");
            }

            if (defaultMode.Features?.KeyboardMapping?.Mappings is not { Count: 0 })
            {
                errors.Add("内置默认模式必须保持无映射。");
            }

            if (!ReferenceEquals(settings.Modes[0], defaultMode) && settings.Modes[0] != defaultMode)
            {
                errors.Add("内置默认模式必须位于模式列表首位。");
            }
        }

        if (string.IsNullOrWhiteSpace(settings.ActiveModeId) || !modeIds.Contains(settings.ActiveModeId))
        {
            errors.Add("活动模式必须指向已配置的模式。");
        }

        if (!Enum.IsDefined(settings.ShortPressAction))
        {
            errors.Add("短按动作无效。");
        }

        if (settings.ShortPressAction == ShortPressAction.LaunchApplication)
        {
            if (settings.ApplicationLaunch is null || string.IsNullOrWhiteSpace(settings.ApplicationLaunch.TargetPath))
            {
                errors.Add("启动应用动作必须配置启动目标。");
            }
            else if (!Enum.IsDefined(settings.ApplicationLaunch.TargetKind))
            {
                errors.Add("应用启动目标类型无效。");
            }
            else if (!Path.IsPathFullyQualified(settings.ApplicationLaunch.TargetPath))
            {
                errors.Add("应用启动目标必须是绝对路径。");
            }
        }

        return errors;
    }

    private static void ValidateMappings(ModeProfile mode, ICollection<string> errors)
    {
        var mappings = mode.Features?.KeyboardMapping?.Mappings;
        if (mappings is null)
        {
            errors.Add($"模式缺少键位映射配置：{mode.Id}");
            return;
        }

        for (var i = 0; i < mappings.Count; i++)
        {
            var mapping = mappings[i];
            if (mapping.From.MatchesSource(mapping.To))
            {
                errors.Add($"映射不能指向自身：{mode.Id}");
            }

            for (var j = 0; j < i; j++)
            {
                if (mapping.From.MatchesSource(mappings[j].From))
                {
                    errors.Add($"来源键重复：{mode.Id}");
                    break;
                }
            }
        }
    }
}
