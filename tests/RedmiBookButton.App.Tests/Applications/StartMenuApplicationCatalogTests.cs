using RedmiBookButton.App.Applications;
using RedmiBookButton.Core.Configuration;
using Xunit;

namespace RedmiBookButton.App.Tests.Applications;

public sealed class StartMenuApplicationCatalogTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "RedmiBookButtonCatalogTests",
        Guid.NewGuid().ToString("N"));
    private readonly string _userStartMenu;
    private readonly string _commonStartMenu;

    public StartMenuApplicationCatalogTests()
    {
        _userStartMenu = Path.Combine(_directory, "user-start-menu");
        _commonStartMenu = Path.Combine(_directory, "common-start-menu");
        Directory.CreateDirectory(_userStartMenu);
        Directory.CreateDirectory(_commonStartMenu);
    }

    [Fact]
    public void GetApplications_ListsShortcutsFromBothRoots()
    {
        File.WriteAllText(Path.Combine(_userStartMenu, "Editor.lnk"), string.Empty);
        File.WriteAllText(Path.Combine(_commonStartMenu, "Browser.lnk"), string.Empty);
        var catalog = new StartMenuApplicationCatalog(new[] { _userStartMenu, _commonStartMenu });

        var applications = catalog.GetApplications();

        Assert.Equal(new[] { "Browser", "Editor" }, applications.Select(application => application.DisplayName));
    }

    [Fact]
    public void GetApplications_UsesFilenameAndPreservesLinkPath()
    {
        var shortcutPath = Path.Combine(_userStartMenu, "Sample App.lnk");
        File.WriteAllText(shortcutPath, "stale shortcut target");
        var catalog = new StartMenuApplicationCatalog(new[] { _userStartMenu });

        var application = Assert.Single(catalog.GetApplications());

        Assert.Equal("Sample App", application.DisplayName);
        Assert.Equal(shortcutPath, application.LaunchSettings.TargetPath);
        Assert.Equal(ApplicationLaunchTargetKind.StartMenuShortcut, application.LaunchSettings.TargetKind);
    }

    [Fact]
    public void GetApplications_IgnoresNonLinksAndMissingRoots()
    {
        File.WriteAllText(Path.Combine(_userStartMenu, "Notes.txt"), string.Empty);
        File.WriteAllText(Path.Combine(_userStartMenu, "Editor.lnk"), string.Empty);
        var missingRoot = Path.Combine(_directory, "missing-start-menu");
        var catalog = new StartMenuApplicationCatalog(new[] { _userStartMenu, missingRoot });

        var applications = catalog.GetApplications();

        var application = Assert.Single(applications);
        Assert.Equal("Editor", application.DisplayName);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
