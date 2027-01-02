using RedmiBookButton.App.Applications;
using RedmiBookButton.Core.Configuration;

namespace RedmiBookButton.App.Tests.Applications;

public sealed class CompositeInstalledApplicationCatalogTests
{
    [Fact]
    public void GetApplications_CombinesUniqueCatalogEntriesInStableOrder()
    {
        var startMenuApplication = new InstalledApplication(
            "Zulu",
            new ApplicationLaunchSettings("C:\\Start Menu\\Zulu.lnk", ApplicationLaunchTargetKind.StartMenuShortcut));
        var registryApplication = new InstalledApplication(
            "Alpha",
            new ApplicationLaunchSettings("C:\\Program Files\\Alpha\\alpha.exe", ApplicationLaunchTargetKind.Executable));
        var catalog = new CompositeInstalledApplicationCatalog(
            new IInstalledApplicationCatalog[]
            {
                new FixedCatalog(startMenuApplication),
                new FixedCatalog(registryApplication)
            },
            new NullShortcutTargetResolver());

        var applications = catalog.GetApplications();

        Assert.Equal(new[] { "Alpha", "Zulu" }, applications.Select(application => application.DisplayName));
        Assert.Contains(applications, application => application.LaunchSettings.TargetKind == ApplicationLaunchTargetKind.StartMenuShortcut);
        Assert.Contains(applications, application => application.LaunchSettings.TargetKind == ApplicationLaunchTargetKind.Executable);
    }

    [Fact]
    public void GetApplications_KeepsDistinctShortcutsForTheSameExecutable()
    {
        const string firstShortcutPath = @"C:\Start Menu\Tool.lnk";
        const string secondShortcutPath = @"C:\Start Menu\Tool with arguments.lnk";
        const string executablePath = @"C:\Program Files\Tool\tool.exe";
        var firstShortcut = new InstalledApplication(
            "Tool",
            new ApplicationLaunchSettings(firstShortcutPath, ApplicationLaunchTargetKind.StartMenuShortcut));
        var secondShortcut = new InstalledApplication(
            "Tool (arguments)",
            new ApplicationLaunchSettings(secondShortcutPath, ApplicationLaunchTargetKind.StartMenuShortcut));
        var registryApplication = new InstalledApplication(
            "Tool executable",
            new ApplicationLaunchSettings(executablePath, ApplicationLaunchTargetKind.Executable));
        var resolver = new MappedShortcutTargetResolver(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [firstShortcutPath] = executablePath,
            [secondShortcutPath] = executablePath
        });
        var catalog = new CompositeInstalledApplicationCatalog(
            new IInstalledApplicationCatalog[]
            {
                new FixedCatalog(firstShortcut),
                new FixedCatalog(secondShortcut),
                new FixedCatalog(registryApplication)
            },
            resolver);

        var applications = catalog.GetApplications();

        Assert.Equal(2, applications.Count);
        Assert.Contains(firstShortcut, applications);
        Assert.Contains(secondShortcut, applications);
        Assert.DoesNotContain(registryApplication, applications);
    }

    [Fact]
    public void GetApplications_PrefersStartMenuLinkForMatchingExecutableTarget()
    {
        const string shortcutPath = @"C:\Start Menu\Shared.lnk";
        const string executablePath = @"C:\Program Files\Shared\shared.exe";
        var startMenuApplication = new InstalledApplication(
            "Start Menu Name",
            new ApplicationLaunchSettings(shortcutPath, ApplicationLaunchTargetKind.StartMenuShortcut));
        var registryApplication = new InstalledApplication(
            "Registry Name",
            new ApplicationLaunchSettings(executablePath.ToUpperInvariant(), ApplicationLaunchTargetKind.Executable));
        var catalog = new CompositeInstalledApplicationCatalog(
            new IInstalledApplicationCatalog[]
            {
                new FixedCatalog(startMenuApplication),
                new FixedCatalog(registryApplication)
            },
            new FixedShortcutTargetResolver(shortcutPath, executablePath));

        var application = Assert.Single(catalog.GetApplications());

        Assert.Same(startMenuApplication, application);
        Assert.Equal(shortcutPath, application.LaunchSettings.TargetPath);
        Assert.Equal(ApplicationLaunchTargetKind.StartMenuShortcut, application.LaunchSettings.TargetKind);
    }

    private sealed class NullShortcutTargetResolver : IStartMenuShortcutTargetResolver
    {
        public string? ResolveTargetPath(string shortcutPath) => null;
    }

    private sealed class FixedShortcutTargetResolver(string shortcutPath, string targetPath)
        : IStartMenuShortcutTargetResolver
    {
        public string? ResolveTargetPath(string candidatePath)
        {
            return string.Equals(candidatePath, shortcutPath, StringComparison.OrdinalIgnoreCase)
                ? targetPath
                : null;
        }
    }

    private sealed class MappedShortcutTargetResolver(IReadOnlyDictionary<string, string> targetPaths)
        : IStartMenuShortcutTargetResolver
    {
        public string? ResolveTargetPath(string shortcutPath)
        {
            return targetPaths.TryGetValue(shortcutPath, out var targetPath) ? targetPath : null;
        }
    }

    private sealed class FixedCatalog(params InstalledApplication[] applications) : IInstalledApplicationCatalog
    {
        public IReadOnlyList<InstalledApplication> GetApplications() => applications;
    }
}
