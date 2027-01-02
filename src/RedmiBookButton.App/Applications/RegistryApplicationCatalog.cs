using System.ComponentModel;
using System.Security;
using Microsoft.Win32;
using RedmiBookButton.Core.Configuration;

namespace RedmiBookButton.App.Applications;

public sealed class RegistryApplicationCatalog : IInstalledApplicationCatalog
{
    private static readonly RegistryHive[] Hives = [RegistryHive.CurrentUser, RegistryHive.LocalMachine];
    private static readonly RegistryView[] Views = [RegistryView.Registry32, RegistryView.Registry64];

    private readonly IRegistryApplicationDataSource _dataSource;

    public RegistryApplicationCatalog(IRegistryApplicationDataSource? dataSource = null)
    {
        _dataSource = dataSource ?? new WindowsRegistryApplicationDataSource();
    }

    public IReadOnlyList<InstalledApplication> GetApplications()
    {
        var applications = new List<InstalledApplication>();
        var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var hive in Hives)
        {
            foreach (var view in Views)
            {
                IReadOnlyList<RegistryApplicationRegistration> registrations;
                try
                {
                    registrations = _dataSource.ReadAppPaths(hive, view);
                }
                catch (Exception exception) when (IsRegistryReadException(exception))
                {
                    continue;
                }

                foreach (var registration in registrations)
                {
                    if (!TryNormalizeExecutablePath(registration.ExecutablePath, out var executablePath)
                        || !seenPaths.Add(executablePath))
                    {
                        continue;
                    }

                    var displayName = GetDisplayName(registration, executablePath);
                    if (string.IsNullOrWhiteSpace(displayName))
                    {
                        continue;
                    }

                    applications.Add(new InstalledApplication(
                        displayName,
                        new ApplicationLaunchSettings(executablePath, ApplicationLaunchTargetKind.Executable)));
                }
            }
        }

        return applications
            .OrderBy(application => application.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(application => application.LaunchSettings.TargetPath, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static string GetDisplayName(RegistryApplicationRegistration registration, string executablePath)
    {
        if (!string.IsNullOrWhiteSpace(registration.DisplayName))
        {
            return registration.DisplayName.Trim();
        }

        var keyName = Path.GetFileNameWithoutExtension(registration.KeyName);
        return string.IsNullOrWhiteSpace(keyName)
            ? Path.GetFileNameWithoutExtension(executablePath)
            : keyName;
    }

    private static bool TryNormalizeExecutablePath(string? value, out string executablePath)
    {
        executablePath = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var path = Environment.ExpandEnvironmentVariables(value.Trim());
        if (ContainsUnexpandedEnvironmentVariable(path))
        {
            return false;
        }

        var startsWithQuote = path.StartsWith('"');
        var endsWithQuote = path.EndsWith('"');
        if (startsWithQuote != endsWithQuote)
        {
            return false;
        }

        if (startsWithQuote)
        {
            path = path[1..^1];
        }

        if (path.Length == 0
            || path.Contains('"')
            || !Path.IsPathFullyQualified(path)
            || !string.Equals(Path.GetExtension(path), ".exe", StringComparison.OrdinalIgnoreCase)
            || IsPackagedApplicationPath(path))
        {
            return false;
        }

        try
        {
            executablePath = Path.GetFullPath(path);
            return File.Exists(executablePath);
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or NotSupportedException or SecurityException)
        {
            executablePath = string.Empty;
            return false;
        }
    }

    private static bool ContainsUnexpandedEnvironmentVariable(string path)
    {
        var start = path.IndexOf('%');
        while (start >= 0)
        {
            var end = path.IndexOf('%', start + 1);
            if (end < 0)
            {
                return false;
            }

            if (end > start + 1)
            {
                return true;
            }

            start = path.IndexOf('%', end + 1);
        }

        return false;
    }

    private static bool IsPackagedApplicationPath(string path)
    {
        return path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .Any(part => string.Equals(part, "WindowsApps", StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsRegistryReadException(Exception exception)
    {
        return exception is IOException
            or UnauthorizedAccessException
            or SecurityException
            or ArgumentException
            or PlatformNotSupportedException
            or Win32Exception;
    }
}
