using System.ComponentModel;
using System.Diagnostics;
using RedmiBookButton.Core.Configuration;

namespace RedmiBookButton.App.Applications;

public sealed class WindowsApplicationLauncher : IApplicationLauncher
{
    public Task<ApplicationLaunchResult> LaunchAsync(ApplicationLaunchSettings target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return Task.Run(() => Launch(target));
    }

    private static ApplicationLaunchResult Launch(ApplicationLaunchSettings target)
    {
        if (string.IsNullOrWhiteSpace(target.TargetPath))
        {
            return new ApplicationLaunchResult(false, "启动目标路径为空。");
        }

        if (!Enum.IsDefined(target.TargetKind))
        {
            return new ApplicationLaunchResult(false, "应用启动目标类型无效。");
        }

        if (!Path.IsPathFullyQualified(target.TargetPath))
        {
            return new ApplicationLaunchResult(false, "应用启动目标必须是绝对路径。");
        }

        if (!File.Exists(target.TargetPath))
        {
            return new ApplicationLaunchResult(false, $"找不到启动目标：{target.TargetPath}");
        }

        try
        {
            var process = Process.Start(new ProcessStartInfo
            {
                FileName = target.TargetPath,
                UseShellExecute = true
            });
            process?.Dispose();
            return new ApplicationLaunchResult(true, null);
        }
        catch (Exception exception) when (exception is ArgumentException
            or IOException
            or InvalidOperationException
            or UnauthorizedAccessException
            or Win32Exception)
        {
            return new ApplicationLaunchResult(false, $"启动应用失败：{exception.Message}");
        }
    }
}
