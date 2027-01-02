namespace RedmiBookButton.App.Applications;

public sealed record RegistryApplicationRegistration(
    string KeyName,
    string? ExecutablePath,
    string? DisplayName);
