using System.ComponentModel;
using System.Security;
using Microsoft.Win32;

namespace RedmiBookButton.App.Applications;

public sealed class WindowsRegistryApplicationDataSource : IRegistryApplicationDataSource
{
    private const string AppPathsKeyPath = @"Software\Microsoft\Windows\CurrentVersion\App Paths";

    public IReadOnlyList<RegistryApplicationRegistration> ReadAppPaths(RegistryHive hive, RegistryView view)
    {
        using var rootKey = RegistryKey.OpenBaseKey(hive, view);
        using var appPathsKey = rootKey.OpenSubKey(AppPathsKeyPath, writable: false);
        if (appPathsKey is null)
        {
            return Array.Empty<RegistryApplicationRegistration>();
        }

        string[] keyNames;
        try
        {
            keyNames = appPathsKey.GetSubKeyNames();
        }
        catch (Exception exception) when (IsRegistryReadException(exception))
        {
            return Array.Empty<RegistryApplicationRegistration>();
        }

        var registrations = new List<RegistryApplicationRegistration>();
        foreach (var keyName in keyNames)
        {
            try
            {
                using var appPathKey = appPathsKey.OpenSubKey(keyName, writable: false);
                if (appPathKey is null)
                {
                    continue;
                }

                var executablePath = appPathKey.GetValue(
                    name: null,
                    defaultValue: null,
                    options: RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
                if (string.IsNullOrWhiteSpace(executablePath))
                {
                    continue;
                }

                var displayName = appPathKey.GetValue(
                    name: "FriendlyAppName",
                    defaultValue: null,
                    options: RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
                registrations.Add(new RegistryApplicationRegistration(keyName, executablePath, displayName));
            }
            catch (Exception exception) when (IsRegistryReadException(exception))
            {
            }
        }

        return registrations;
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
