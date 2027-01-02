using RedmiBookButton.App.Applications;
using RedmiBookButton.App.Tray;

namespace RedmiBookButton.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        var applicationCatalog = new CompositeInstalledApplicationCatalog(
            new IInstalledApplicationCatalog[]
            {
                new StartMenuApplicationCatalog(),
                new RegistryApplicationCatalog()
            },
            new WindowsStartMenuShortcutTargetResolver());
        var applicationLauncher = new WindowsApplicationLauncher();
        var actionDispatcher = new ShortPressActionDispatcher(applicationLauncher);
        using var context = new TrayApplicationContext(actionDispatcher, applicationCatalog);
        Application.Run(context);
    }
}