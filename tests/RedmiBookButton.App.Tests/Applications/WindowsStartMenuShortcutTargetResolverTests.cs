using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using RedmiBookButton.App.Applications;

namespace RedmiBookButton.App.Tests.Applications;

public sealed class WindowsStartMenuShortcutTargetResolverTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "RedmiBookButtonShortcutResolverTests",
        Guid.NewGuid().ToString("N"));

    public WindowsStartMenuShortcutTargetResolverTests()
    {
        Directory.CreateDirectory(_directory);
    }

    [Fact]
    public void ResolveTargetPath_ReturnsExecutableTargetFromShortcut()
    {
        var targetPath = Path.Combine(_directory, "Sample App.exe");
        var shortcutPath = Path.Combine(_directory, "Sample App.lnk");
        File.WriteAllText(targetPath, string.Empty);

        var resolvedPath = RunInSta(() =>
        {
            CreateShortcut(shortcutPath, targetPath);
            return new WindowsStartMenuShortcutTargetResolver().ResolveTargetPath(shortcutPath);
        });

        Assert.Equal(targetPath, resolvedPath);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private static void CreateShortcut(string shortcutPath, string targetPath)
    {
        var shellType = Type.GetTypeFromProgID("WScript.Shell", throwOnError: false)
            ?? throw new InvalidOperationException("Windows Script Host is unavailable.");
        object? shell = null;
        object? shortcut = null;
        try
        {
            shell = Activator.CreateInstance(shellType)
                ?? throw new InvalidOperationException("Could not create the Windows Shell object.");
            dynamic shellDispatch = shell;
            shortcut = shellDispatch.CreateShortcut(shortcutPath);
            dynamic shortcutDispatch = shortcut;
            shortcutDispatch.TargetPath = targetPath;
            shortcutDispatch.Save();
        }
        finally
        {
            ReleaseComObject(shortcut);
            ReleaseComObject(shell);
        }
    }

    private static void ReleaseComObject(object? value)
    {
        if (value is not null && Marshal.IsComObject(value))
        {
            Marshal.FinalReleaseComObject(value);
        }
    }

    private static T RunInSta<T>(Func<T> action)
    {
        T result = default!;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                result = action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return result;
    }
}
