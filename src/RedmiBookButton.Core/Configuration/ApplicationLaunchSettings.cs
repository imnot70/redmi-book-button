namespace RedmiBookButton.Core.Configuration;

public enum ApplicationLaunchTargetKind
{
    StartMenuShortcut,
    Executable
}

public sealed record ApplicationLaunchSettings(string TargetPath, ApplicationLaunchTargetKind TargetKind);
