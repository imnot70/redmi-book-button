using System.Text.Json;
using RedmiBookButton.Core.Configuration;
using Xunit;

namespace RedmiBookButton.Core.Tests.Configuration;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "RedmiBookButtonTests", Guid.NewGuid().ToString("N"));

    public SettingsStoreTests()
    {
        Directory.CreateDirectory(_directory);
    }

    [Fact]
    public void RoundTripsVersionedSettings()
    {
        var store = new SettingsStore();
        var path = Path.Combine(_directory, "settings.json");
        var settings = AppSettingsDefaults.Create();

        store.SaveAtomic(path, settings);
        var loaded = store.LoadOrDefault(path);

        Assert.False(loaded.RequiresExplicitSave);
        Assert.Null(loaded.Warning);
        Assert.Equal(settings.SchemaVersion, loaded.Settings.SchemaVersion);
        Assert.Equal(settings.ActiveModeId, loaded.Settings.ActiveModeId);
        Assert.Equal(settings.Modes[0].Name, loaded.Settings.Modes[0].Name);
    }

    [Fact]
    public void CorruptJsonReturnsDefaultModeWithWarning()
    {
        var store = new SettingsStore();
        var path = Path.Combine(_directory, "settings.json");
        const string original = "{ invalid json";
        File.WriteAllText(path, original);

        var loaded = store.LoadOrDefault(path);

        Assert.Equal("default", loaded.Settings.ActiveModeId);
        Assert.True(loaded.RequiresExplicitSave);
        Assert.NotNull(loaded.Warning);
        Assert.Equal(original, File.ReadAllText(path));
    }

    [Fact]
    public void UnsupportedSchemaReturnsDefaultAndPreservesOriginal()
    {
        var store = new SettingsStore();
        var path = Path.Combine(_directory, "settings.json");
        const string original = "{\"schemaVersion\":99,\"activeModeId\":\"future\"}";
        File.WriteAllText(path, original);

        var loaded = store.LoadOrDefault(path);

        Assert.Equal("default", loaded.Settings.ActiveModeId);
        Assert.True(loaded.RequiresExplicitSave);
        Assert.NotNull(loaded.Warning);
        Assert.Equal(original, File.ReadAllText(path));
    }

    [Fact]
    public void SaveAtomicFailureDoesNotReplaceExistingFile()
    {
        var store = new SettingsStore();
        var path = Path.Combine(_directory, "settings.json");
        var original = JsonSerializer.Serialize(AppSettingsDefaults.Create());
        File.WriteAllText(path, original);

        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.Throws<IOException>(() => store.SaveAtomic(path, AppSettingsDefaults.Create() with { LongPressThresholdMs = 900 }));
        }

        Assert.Equal(original, File.ReadAllText(path));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
