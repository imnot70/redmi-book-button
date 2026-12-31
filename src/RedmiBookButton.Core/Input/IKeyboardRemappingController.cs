using RedmiBookButton.Core.Modes;

namespace RedmiBookButton.Core.Input;

public interface IKeyboardRemappingController
{
    ModeFeatureResult Enable(IReadOnlyList<KeyMapping> mappings);

    ModeFeatureResult Disable();
}
