namespace RedmiBookButton.App.Applications;

public interface IInstalledApplicationCatalog
{
    IReadOnlyList<InstalledApplication> GetApplications();
}
