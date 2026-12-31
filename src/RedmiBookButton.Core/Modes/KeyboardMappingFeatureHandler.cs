using RedmiBookButton.Core.Input;

namespace RedmiBookButton.Core.Modes;

public sealed class KeyboardMappingFeatureHandler(IKeyboardRemappingController controller) : IModeFeatureHandler
{
    private readonly IKeyboardRemappingController _controller = controller ?? throw new ArgumentNullException(nameof(controller));

    public string FeatureId => "keyboardMapping";

    public IReadOnlyList<string> Validate(ModeProfile mode)
    {
        if (mode.Features?.KeyboardMapping?.Mappings is not { } mappings)
        {
            return new[] { $"模式缺少键位映射配置：{mode.Id}" };
        }

        var errors = new List<string>();
        for (var index = 0; index < mappings.Count; index++)
        {
            var mapping = mappings[index];
            if (mapping.From == mapping.To)
            {
                errors.Add($"键位映射不能指向自身：{mode.Id}");
            }

            for (var earlier = 0; earlier < index; earlier++)
            {
                if (mapping.From.MatchesSource(mappings[earlier].From))
                {
                    errors.Add($"键位映射来源键重复：{mode.Id}");
                    break;
                }
            }
        }

        return errors;
    }

    public ModeFeatureResult Apply(ModeProfile mode)
    {
        var errors = Validate(mode);
        if (errors.Count != 0)
        {
            return new ModeFeatureResult(false, string.Join(" ", errors));
        }

        var mappings = mode.Features.KeyboardMapping.Mappings;
        return mappings.Count == 0
            ? _controller.Disable()
            : _controller.Enable(mappings);
    }
}
