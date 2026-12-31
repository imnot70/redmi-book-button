namespace RedmiBookButton.Core.Modes;

public sealed record ModeFeatureResult(bool Succeeded, string? Message);

public interface IModeFeatureHandler
{
    string FeatureId { get; }

    IReadOnlyList<string> Validate(ModeProfile mode);

    ModeFeatureResult Apply(ModeProfile mode);
}
