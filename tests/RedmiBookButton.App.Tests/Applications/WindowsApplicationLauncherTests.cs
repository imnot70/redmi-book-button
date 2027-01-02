using RedmiBookButton.App.Applications;
using RedmiBookButton.Core.Configuration;
using Xunit;

namespace RedmiBookButton.App.Tests.Applications;

public sealed class WindowsApplicationLauncherTests
{
    [Fact]
    public async Task LaunchAsync_ReturnsFailureForMissingTarget()
    {
        var target = new ApplicationLaunchSettings(
            Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "missing.exe"),
            ApplicationLaunchTargetKind.Executable);
        var launcher = new WindowsApplicationLauncher();

        var result = await launcher.LaunchAsync(target);

        Assert.False(result.Succeeded);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorMessage));
    }

    [Fact]
    public async Task LaunchAsync_RejectsRelativeTargetPath()
    {
        var target = new ApplicationLaunchSettings(
            $"relative-{Guid.NewGuid():N}.exe",
            ApplicationLaunchTargetKind.Executable);
        var launcher = new WindowsApplicationLauncher();

        var result = await launcher.LaunchAsync(target);

        Assert.False(result.Succeeded);
        Assert.Contains("绝对路径", result.ErrorMessage ?? string.Empty);
    }
}
