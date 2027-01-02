using RedmiBookButton.Core.Configuration;

namespace RedmiBookButton.App.Applications;

public sealed class StartMenuApplicationCatalog : IInstalledApplicationCatalog
{
    private readonly IReadOnlyList<string> _roots;

    public StartMenuApplicationCatalog(IEnumerable<string>? roots = null)
    {
        _roots = (roots ?? GetStartMenuRoots())
            .Where(root => !string.IsNullOrWhiteSpace(root))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public IReadOnlyList<InstalledApplication> GetApplications()
    {
        var applications = new List<InstalledApplication>();
        foreach (var root in _roots)
        {
            if (!Directory.Exists(root))
            {
                continue;
            }

            try
            {
                foreach (var shortcutPath in Directory.EnumerateFiles(root, "*.lnk", SearchOption.AllDirectories))
                {
                    var displayName = Path.GetFileNameWithoutExtension(shortcutPath);
                    if (string.IsNullOrWhiteSpace(displayName))
                    {
                        continue;
                    }

                    applications.Add(new InstalledApplication(
                        displayName,
                        new ApplicationLaunchSettings(shortcutPath, ApplicationLaunchTargetKind.StartMenuShortcut)));
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
            }
        }

        return applications
            .OrderBy(application => application.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(application => application.LaunchSettings.TargetPath, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static IEnumerable<string> GetStartMenuRoots()
    {
        yield return Environment.GetFolderPath(Environment.SpecialFolder.StartMenu);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu);
    }
}
