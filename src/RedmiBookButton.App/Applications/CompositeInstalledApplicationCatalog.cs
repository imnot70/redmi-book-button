using RedmiBookButton.Core.Configuration;

namespace RedmiBookButton.App.Applications;

public sealed class CompositeInstalledApplicationCatalog : IInstalledApplicationCatalog
{
    private readonly IReadOnlyList<IInstalledApplicationCatalog> _catalogs;
    private readonly IStartMenuShortcutTargetResolver _shortcutTargetResolver;

    public CompositeInstalledApplicationCatalog(
        IEnumerable<IInstalledApplicationCatalog> catalogs,
        IStartMenuShortcutTargetResolver shortcutTargetResolver)
    {
        ArgumentNullException.ThrowIfNull(catalogs);
        ArgumentNullException.ThrowIfNull(shortcutTargetResolver);
        _catalogs = catalogs.ToArray();
        _shortcutTargetResolver = shortcutTargetResolver;
    }

    public IReadOnlyList<InstalledApplication> GetApplications()
    {
        var applications = new List<InstalledApplication>();
        var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var catalog in _catalogs)
        {
            foreach (var application in catalog.GetApplications())
            {
                var identityPath = application.LaunchSettings.TargetPath;
                if (application.LaunchSettings.TargetKind == ApplicationLaunchTargetKind.StartMenuShortcut)
                {
                    identityPath = _shortcutTargetResolver.ResolveTargetPath(identityPath) ?? identityPath;
                    seenPaths.Add(NormalizePath(identityPath));
                    applications.Add(application);
                }
                else if (seenPaths.Add(NormalizePath(identityPath)))
                {
                    applications.Add(application);
                }
            }
        }

        return applications
            .OrderBy(application => application.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(application => application.LaunchSettings.TargetPath, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static string NormalizePath(string path)
    {
        if (!Path.IsPathFullyQualified(path))
        {
            return path;
        }

        try
        {
            return Path.GetFullPath(path);
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or NotSupportedException)
        {
            return path;
        }
    }
}
