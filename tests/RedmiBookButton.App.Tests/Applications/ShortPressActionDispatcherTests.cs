using RedmiBookButton.App.Applications;
using RedmiBookButton.Core.Configuration;
using RedmiBookButton.Core.Modes;
using Xunit;

namespace RedmiBookButton.App.Tests.Applications;

public sealed class ShortPressActionDispatcherTests
{
    [Fact]
    public async Task DispatchAsync_NoneCallsNeitherDependency()
    {
        var launcher = new FakeApplicationLauncher();
        var dispatcher = new ShortPressActionDispatcher(launcher);
        var cycleCalls = 0;

        var result = await dispatcher.DispatchAsync(
            ShortPressAction.None,
            target: null,
            () =>
            {
                cycleCalls++;
                return CreateModeSwitchResult();
            });

        Assert.Null(result.ModeSwitch);
        Assert.Null(result.ApplicationLaunch);
        Assert.Equal(0, cycleCalls);
        Assert.Equal(0, launcher.CallCount);
    }

    [Fact]
    public async Task DispatchAsync_CycleModesCallsCycleOnly()
    {
        var launcher = new FakeApplicationLauncher();
        var dispatcher = new ShortPressActionDispatcher(launcher);
        var expected = CreateModeSwitchResult();
        var cycleCalls = 0;

        var result = await dispatcher.DispatchAsync(
            ShortPressAction.CycleModes,
            target: null,
            () =>
            {
                cycleCalls++;
                return expected;
            });

        Assert.Same(expected, result.ModeSwitch);
        Assert.Null(result.ApplicationLaunch);
        Assert.Equal(1, cycleCalls);
        Assert.Equal(0, launcher.CallCount);
    }

    [Fact]
    public async Task DispatchAsync_LaunchApplicationCallsLauncherOnceWithoutCycling()
    {
        var target = CreateTarget();
        var launcher = new FakeApplicationLauncher();
        var dispatcher = new ShortPressActionDispatcher(launcher);
        var cycleCalls = 0;

        var result = await dispatcher.DispatchAsync(
            ShortPressAction.LaunchApplication,
            target,
            () =>
            {
                cycleCalls++;
                return CreateModeSwitchResult();
            });

        Assert.Null(result.ModeSwitch);
        Assert.True(result.ApplicationLaunch?.Succeeded);
        Assert.Equal(target, launcher.LastTarget);
        Assert.Equal(1, launcher.CallCount);
        Assert.Equal(0, cycleCalls);
    }

    [Fact]
    public async Task DispatchAsync_PassesTargetPathWithSpacesUnchanged()
    {
        var target = new ApplicationLaunchSettings(
            @"C:\Program Files\Sample App\sample.exe",
            ApplicationLaunchTargetKind.Executable);
        var launcher = new FakeApplicationLauncher();
        var dispatcher = new ShortPressActionDispatcher(launcher);

        await dispatcher.DispatchAsync(ShortPressAction.LaunchApplication, target, CreateModeSwitchResult);

        Assert.Equal(@"C:\Program Files\Sample App\sample.exe", launcher.LastTarget?.TargetPath);
    }

    [Fact]
    public async Task DispatchAsync_ReturnsLaunchFailure()
    {
        var launcher = new FakeApplicationLauncher
        {
            Result = new ApplicationLaunchResult(false, "目标不可用。")
        };
        var dispatcher = new ShortPressActionDispatcher(launcher);

        var result = await dispatcher.DispatchAsync(
            ShortPressAction.LaunchApplication,
            CreateTarget(),
            CreateModeSwitchResult);

        Assert.False(result.ApplicationLaunch?.Succeeded);
        Assert.Equal("目标不可用。", result.ApplicationLaunch?.ErrorMessage);
        Assert.Null(result.ModeSwitch);
    }

    [Fact]
    public async Task DispatchAsync_ConsecutiveLaunchActionsRemainIndependent()
    {
        var launcher = new FakeApplicationLauncher();
        var dispatcher = new ShortPressActionDispatcher(launcher);
        var target = CreateTarget();

        await dispatcher.DispatchAsync(ShortPressAction.LaunchApplication, target, CreateModeSwitchResult);
        await dispatcher.DispatchAsync(ShortPressAction.LaunchApplication, target, CreateModeSwitchResult);

        Assert.Equal(2, launcher.CallCount);
    }

    private static ApplicationLaunchSettings CreateTarget() => new(
        @"C:\Program Files\Sample App\sample.exe",
        ApplicationLaunchTargetKind.Executable);

    private static ModeSwitchResult CreateModeSwitchResult()
    {
        var mode = AppSettingsDefaults.Create().Modes[0];
        return new ModeSwitchResult(true, true, mode, null);
    }

    private sealed class FakeApplicationLauncher : IApplicationLauncher
    {
        public int CallCount { get; private set; }

        public ApplicationLaunchSettings? LastTarget { get; private set; }

        public ApplicationLaunchResult Result { get; set; } = new(true, null);

        public Task<ApplicationLaunchResult> LaunchAsync(ApplicationLaunchSettings target)
        {
            CallCount++;
            LastTarget = target;
            return Task.FromResult(Result);
        }
    }
}
