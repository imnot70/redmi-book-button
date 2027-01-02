using RedmiBookButton.Core.Configuration;

namespace RedmiBookButton.App.Applications;

public sealed record ApplicationLaunchResult(bool Succeeded, string? ErrorMessage);

public interface IApplicationLauncher
{
    Task<ApplicationLaunchResult> LaunchAsync(ApplicationLaunchSettings target);
}
