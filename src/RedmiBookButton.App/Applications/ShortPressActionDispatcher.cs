using RedmiBookButton.Core.Configuration;
using RedmiBookButton.Core.Modes;

namespace RedmiBookButton.App.Applications;

public sealed record ShortPressActionExecutionResult(
    ModeSwitchResult? ModeSwitch,
    ApplicationLaunchResult? ApplicationLaunch);

public sealed class ShortPressActionDispatcher
{
    private readonly IApplicationLauncher _applicationLauncher;

    public ShortPressActionDispatcher(IApplicationLauncher applicationLauncher)
    {
        _applicationLauncher = applicationLauncher ?? throw new ArgumentNullException(nameof(applicationLauncher));
    }

    public async Task<ShortPressActionExecutionResult> DispatchAsync(
        ShortPressAction action,
        ApplicationLaunchSettings? target,
        Func<ModeSwitchResult> cycleModes)
    {
        ArgumentNullException.ThrowIfNull(cycleModes);

        switch (action)
        {
            case ShortPressAction.None:
                return new ShortPressActionExecutionResult(null, null);
            case ShortPressAction.CycleModes:
                return new ShortPressActionExecutionResult(cycleModes(), null);
            case ShortPressAction.LaunchApplication:
                if (target is null || string.IsNullOrWhiteSpace(target.TargetPath))
                {
                    return new ShortPressActionExecutionResult(
                        null,
                        new ApplicationLaunchResult(false, "还没有配置要启动的应用。"));
                }

                try
                {
                    var launchResult = await _applicationLauncher.LaunchAsync(target).ConfigureAwait(false);
                    return new ShortPressActionExecutionResult(null, launchResult);
                }
                catch (Exception exception)
                {
                    return new ShortPressActionExecutionResult(
                        null,
                        new ApplicationLaunchResult(false, $"启动应用失败：{exception.Message}"));
                }
            default:
                return new ShortPressActionExecutionResult(null, new ApplicationLaunchResult(false, "短按动作无效。"));
        }
    }
}
