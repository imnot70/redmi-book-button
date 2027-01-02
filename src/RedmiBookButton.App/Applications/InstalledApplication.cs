using RedmiBookButton.Core.Configuration;

namespace RedmiBookButton.App.Applications;

public sealed record InstalledApplication(string DisplayName, ApplicationLaunchSettings LaunchSettings);
