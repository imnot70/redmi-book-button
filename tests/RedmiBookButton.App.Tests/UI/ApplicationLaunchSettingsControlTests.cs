using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Forms;
using RedmiBookButton.App.Applications;
using RedmiBookButton.App.UI;
using RedmiBookButton.Core.Configuration;
using Xunit;

namespace RedmiBookButton.App.Tests.UI;

public sealed class ApplicationLaunchSettingsControlTests
{
    [Fact]
    public void ApplicationLaunchSettingsControl_SelectsStartMenuTarget()
    {
        var expected = new ApplicationLaunchSettings(
            @"C:\ProgramData\Microsoft\Windows\Start Menu\Programs\Editor.lnk",
            ApplicationLaunchTargetKind.StartMenuShortcut);
        var application = new InstalledApplication("Editor", expected);

        var actual = RunInSta(() =>
        {
            using var control = new ApplicationLaunchSettingsControl(new FakeApplicationCatalog(new[] { application }));
            var selector = FindControl<ComboBox>(control);
            Assert.Single(selector.Items);
            selector.SelectedIndex = 0;

            Assert.True(control.TryGetTarget(out var target, out var error), error);
            return target;
        });

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void ApplicationLaunchSettingsControl_LoadsCustomExeTarget()
    {
        var expected = new ApplicationLaunchSettings(
            @"C:\Program Files\Sample App\sample.exe",
            ApplicationLaunchTargetKind.Executable);

        var actual = RunInSta(() =>
        {
            using var control = new ApplicationLaunchSettingsControl(new FakeApplicationCatalog(Array.Empty<InstalledApplication>()));
            control.LoadTarget(expected);
            Assert.True(control.TryGetTarget(out var target, out var error), error);
            return target;
        });

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void ApplicationLaunchSettingsControl_TreatsBlankTargetAsUnconfigured()
    {
        var actual = RunInSta(() =>
        {
            using var control = new ApplicationLaunchSettingsControl(new FakeApplicationCatalog(Array.Empty<InstalledApplication>()));
            control.LoadTarget(new ApplicationLaunchSettings(" ", ApplicationLaunchTargetKind.Executable));

            Assert.True(control.TryGetTarget(out var target, out var error), error);
            Assert.Null(error);
            return target;
        });

        Assert.Null(actual);
    }

    [Fact]
    public void ApplicationLaunchSettingsControl_NoSelectionReturnsNull()
    {
        var actual = RunInSta(() =>
        {
            using var control = new ApplicationLaunchSettingsControl(new FakeApplicationCatalog(Array.Empty<InstalledApplication>()));
            Assert.True(control.TryGetTarget(out var target, out var error), error);
            return target;
        });

        Assert.Null(actual);
    }

    private static T FindControl<T>(Control root)
        where T : Control
    {
        if (root is T matchingControl)
        {
            return matchingControl;
        }

        foreach (Control child in root.Controls)
        {
            try
            {
                return FindControl<T>(child);
            }
            catch (InvalidOperationException)
            {
            }
        }

        throw new InvalidOperationException($"Could not find a {typeof(T).Name} control.");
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

    private sealed class FakeApplicationCatalog(IReadOnlyList<InstalledApplication> applications) : IInstalledApplicationCatalog
    {
        public IReadOnlyList<InstalledApplication> GetApplications() => applications;
    }
}
