using Microsoft.Win32;
using RedmiBookButton.App.Applications;
using RedmiBookButton.Core.Configuration;

namespace RedmiBookButton.App.Tests.Applications;

public sealed class RegistryApplicationCatalogTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "RedmiBookButtonRegistryCatalogTests",
        Guid.NewGuid().ToString("N"));

    public RegistryApplicationCatalogTests()
    {
        Directory.CreateDirectory(_directory);
    }

    [Fact]
    public void GetApplications_ReadsBothHivesAndRegistryViews()
    {
        var source = new FakeRegistryApplicationDataSource((_, _) => Array.Empty<RegistryApplicationRegistration>());
        var catalog = new RegistryApplicationCatalog(source);

        var applications = catalog.GetApplications();

        Assert.Empty(applications);
        Assert.Equal(4, source.Requests.Count);
        Assert.Contains((RegistryHive.CurrentUser, RegistryView.Registry32), source.Requests);
        Assert.Contains((RegistryHive.CurrentUser, RegistryView.Registry64), source.Requests);
        Assert.Contains((RegistryHive.LocalMachine, RegistryView.Registry32), source.Requests);
        Assert.Contains((RegistryHive.LocalMachine, RegistryView.Registry64), source.Requests);
    }

    [Fact]
    public void GetApplications_UsesQuotedExecutablePathWithSpaces()
    {
        var executablePath = CreateExecutable("Program Files", "Sample App", "sample.exe");
        var source = new FakeRegistryApplicationDataSource((hive, view) =>
            hive == RegistryHive.CurrentUser && view == RegistryView.Registry64
                ? new[] { new RegistryApplicationRegistration("sample.exe", $"\"{executablePath}\"", "Sample App") }
                : Array.Empty<RegistryApplicationRegistration>());
        var catalog = new RegistryApplicationCatalog(source);

        var application = Assert.Single(catalog.GetApplications());

        Assert.Equal("Sample App", application.DisplayName);
        Assert.Equal(executablePath, application.LaunchSettings.TargetPath);
        Assert.Equal(ApplicationLaunchTargetKind.Executable, application.LaunchSettings.TargetKind);
    }

    [Fact]
    public void GetApplications_ExpandsEnvironmentVariables()
    {
        var executablePath = CreateExecutable("Environment App", "app.exe");
        var variableName = $"REDBOOKBUTTON_{Guid.NewGuid():N}";
        var previousValue = Environment.GetEnvironmentVariable(variableName);
        Environment.SetEnvironmentVariable(variableName, Path.GetDirectoryName(executablePath));
        try
        {
            var source = new FakeRegistryApplicationDataSource((hive, view) =>
                hive == RegistryHive.CurrentUser && view == RegistryView.Registry64
                    ? new[] { new RegistryApplicationRegistration("app.exe", $"%{variableName}%\\app.exe", null) }
                    : Array.Empty<RegistryApplicationRegistration>());
            var catalog = new RegistryApplicationCatalog(source);

            var application = Assert.Single(catalog.GetApplications());

            Assert.Equal("app", application.DisplayName);
            Assert.Equal(executablePath, application.LaunchSettings.TargetPath);
        }
        finally
        {
            Environment.SetEnvironmentVariable(variableName, previousValue);
        }
    }

    [Fact]
    public void GetApplications_IgnoresInvalidAndPackagedApplicationPaths()
    {
        var existingExe = CreateExecutable("Existing", "app.exe");
        var existingText = Path.Combine(_directory, "notes.txt");
        File.WriteAllText(existingText, string.Empty);
        var quotedWithArguments = $"\"{existingExe}\" --profile test";
        var packagedExe = CreateExecutable("WindowsApps", "Package", "app.exe");
        var source = new FakeRegistryApplicationDataSource((hive, view) =>
            hive == RegistryHive.CurrentUser && view == RegistryView.Registry64
                ? new[]
                {
                    new RegistryApplicationRegistration("relative.exe", "relative.exe", "Relative"),
                    new RegistryApplicationRegistration("missing.exe", Path.Combine(_directory, "missing.exe"), "Missing"),
                    new RegistryApplicationRegistration("notes.txt", existingText, "Text"),
                    new RegistryApplicationRegistration("arguments.exe", quotedWithArguments, "Arguments"),
                    new RegistryApplicationRegistration("packaged.exe", packagedExe, "Packaged"),
                    new RegistryApplicationRegistration("unmatched.exe", $"\"{existingExe}", "Unmatched quote")
                }
                : Array.Empty<RegistryApplicationRegistration>());
        var catalog = new RegistryApplicationCatalog(source);

        var applications = catalog.GetApplications();

        Assert.Empty(applications);
    }

    [Fact]
    public void GetApplications_ContinuesAfterAnInaccessibleRegistryView()
    {
        var executablePath = CreateExecutable("Available", "app.exe");
        var source = new FakeRegistryApplicationDataSource((hive, view) =>
        {
            if (hive == RegistryHive.CurrentUser && view == RegistryView.Registry32)
            {
                throw new UnauthorizedAccessException();
            }

            return hive == RegistryHive.LocalMachine && view == RegistryView.Registry64
                ? new[] { new RegistryApplicationRegistration("app.exe", executablePath, "Available App") }
                : Array.Empty<RegistryApplicationRegistration>();
        });
        var catalog = new RegistryApplicationCatalog(source);

        var application = Assert.Single(catalog.GetApplications());

        Assert.Equal("Available App", application.DisplayName);
        Assert.Equal(executablePath, application.LaunchSettings.TargetPath);
    }

    [Fact]
    public void GetApplications_DeduplicatesNormalizedPathsAcrossViews()
    {
        var executablePath = CreateExecutable("Duplicate", "app.exe");
        var source = new FakeRegistryApplicationDataSource((hive, view) =>
            hive == RegistryHive.CurrentUser
                ? new[]
                {
                    new RegistryApplicationRegistration("app.exe", executablePath, "First Name"),
                    new RegistryApplicationRegistration("app.exe", executablePath.ToUpperInvariant(), "Duplicate Name")
                }
                : Array.Empty<RegistryApplicationRegistration>());
        var catalog = new RegistryApplicationCatalog(source);

        var application = Assert.Single(catalog.GetApplications());

        Assert.Equal("First Name", application.DisplayName);
        Assert.Equal(executablePath, application.LaunchSettings.TargetPath);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private string CreateExecutable(params string[] parts)
    {
        var executablePath = Path.Combine(new[] { _directory }.Concat(parts).ToArray());
        Directory.CreateDirectory(Path.GetDirectoryName(executablePath)!);
        File.WriteAllText(executablePath, string.Empty);
        return executablePath;
    }

    private sealed class FakeRegistryApplicationDataSource(
        Func<RegistryHive, RegistryView, IReadOnlyList<RegistryApplicationRegistration>> read)
        : IRegistryApplicationDataSource
    {
        public List<(RegistryHive Hive, RegistryView View)> Requests { get; } = [];

        public IReadOnlyList<RegistryApplicationRegistration> ReadAppPaths(RegistryHive hive, RegistryView view)
        {
            Requests.Add((hive, view));
            return read(hive, view);
        }
    }
}
