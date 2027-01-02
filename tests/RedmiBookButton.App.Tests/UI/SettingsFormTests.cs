using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Forms;
using RedmiBookButton.App.Applications;
using RedmiBookButton.App.Startup;
using RedmiBookButton.App.UI;
using RedmiBookButton.Core.Configuration;
using RedmiBookButton.Core.Modes;
using Xunit;

namespace RedmiBookButton.App.Tests.UI;

public sealed class SettingsFormTests
{
    [Fact]
    public void SettingsForm_OffersLaunchActionAndApplicationTab()
    {
        var offersLaunchConfiguration = RunInSta(() =>
        {
            var settings = AppSettingsDefaults.Create();
            var coordinator = new ModeCoordinator(
                new ModeManager(settings, Array.Empty<IModeFeatureHandler>()),
                new SettingsStore(),
                settings,
                Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "settings.json"));
            using var form = new SettingsForm(
                settings,
                requiresExplicitSave: false,
                loadWarning: null,
                coordinator,
                new StartupRegistrationService("layout-test.exe"),
                new EmptyApplicationCatalog());

            var tabs = Assert.Single(FindControls<TabControl>(form));
            var hasApplicationTab = tabs.TabPages.Cast<TabPage>().Any(page => page.Text == "应用启动");
            var actionSelector = Assert.Single(
                FindControls<ComboBox>(form),
                combo => combo.Items.Cast<object>().Any(item => item.ToString() == "启动配置的应用"));

            return hasApplicationTab && actionSelector.Items.Cast<object>()
                .Any(item => item.ToString() == "启动配置的应用");
        });

        Assert.True(offersLaunchConfiguration);
    }

    [Fact]
    public void SettingsForm_SavePersistsChangedLaunchTarget()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var settingsPath = Path.Combine(directory, "settings.json");
        var originalTarget = new ApplicationLaunchSettings(
            @"C:\Start Menu\Editor.lnk",
            ApplicationLaunchTargetKind.StartMenuShortcut);
        var updatedTarget = new ApplicationLaunchSettings(
            @"C:\Program Files\Sample App\sample.exe",
            ApplicationLaunchTargetKind.Executable);
        var settings = AppSettingsDefaults.Create() with
        {
            ShortPressAction = ShortPressAction.LaunchApplication,
            ApplicationLaunch = originalTarget
        };

        try
        {
            var savedSettings = RunInSta(() =>
            {
                var coordinator = new ModeCoordinator(
                    new ModeManager(settings, Array.Empty<IModeFeatureHandler>()),
                    new SettingsStore(),
                    settings,
                    settingsPath);
                using var form = new SettingsForm(
                    settings,
                    requiresExplicitSave: false,
                    loadWarning: null,
                    coordinator,
                    new StartupRegistrationService("layout-test.exe"),
                    new EmptyApplicationCatalog());
                AppSettings? saved = null;
                form.SettingsSaved += (updated, _) => saved = updated;
                Assert.Single(FindControls<ApplicationLaunchSettingsControl>(form)).LoadTarget(updatedTarget);
                form.ShowInTaskbar = false;
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new System.Drawing.Point(-2000, -2000);
                form.Show();
                Application.DoEvents();
                Assert.Single(FindControls<Button>(form), button => button.Text == "保存").PerformClick();
                Application.DoEvents();
                return saved;
            });

            Assert.NotNull(savedSettings);
            Assert.Equal(updatedTarget, savedSettings.ApplicationLaunch);
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    private static IEnumerable<T> FindControls<T>(Control root)
        where T : Control
    {
        if (root is T matchingControl)
        {
            yield return matchingControl;
        }

        foreach (Control child in root.Controls)
        {
            foreach (var nestedControl in FindControls<T>(child))
            {
                yield return nestedControl;
            }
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

    private sealed class EmptyApplicationCatalog : IInstalledApplicationCatalog
    {
        public IReadOnlyList<InstalledApplication> GetApplications() => Array.Empty<InstalledApplication>();
    }
}
