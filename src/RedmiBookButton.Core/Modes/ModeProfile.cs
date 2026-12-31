using RedmiBookButton.Core.Input;

namespace RedmiBookButton.Core.Modes;

public sealed record KeyboardMappingSettings(IReadOnlyList<KeyMapping> Mappings);

public sealed record ModeFeatureSettings(KeyboardMappingSettings KeyboardMapping);

public sealed record ModeProfile(string Id, string Name, ModeFeatureSettings Features)
{
    public const string DefaultId = "default";
    public const string DefaultName = "默认（无映射）";
}
