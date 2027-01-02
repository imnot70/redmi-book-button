using Microsoft.Win32;

namespace RedmiBookButton.App.Applications;

public interface IRegistryApplicationDataSource
{
    IReadOnlyList<RegistryApplicationRegistration> ReadAppPaths(RegistryHive hive, RegistryView view);
}
