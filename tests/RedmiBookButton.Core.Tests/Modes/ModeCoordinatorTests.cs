using System.Text.Json;
using RedmiBookButton.Core.Configuration;
using RedmiBookButton.Core.Modes;
using Xunit;

namespace RedmiBookButton.Core.Tests.Modes;

public sealed class ModeCoordinatorTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "RedmiBookButtonModeCoordinatorTests", Guid.NewGuid().ToString("N"));

    public ModeCoordinatorTests()
    {
        Directory.CreateDirectory(_directory);
    }

    [Fact]
    public void SaveFailureKeepsRuntimeModeAndReportsUnsaved()
    {
        var path = Path.Combine(_directory, "settings.json");
        var settings = ModeManagerTests.CreateSettings(includeUserModes: true);
        File.WriteAllText(path, JsonSerializer.Serialize(settings));
        var manager = new ModeManager(settings, new[] { new ModeManagerTests.RecordingFeatureHandler() });
        var coordinator = new ModeCoordinator(manager, new SettingsStore(), settings, path);

        ModeSwitchResult result;
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            result = coordinator.CycleNextMode();
        }

        Assert.True(result.Applied);
        Assert.False(result.Persisted);
        Assert.Equal("profile-1", result.ActiveMode.Id);
        Assert.NotNull(result.Warning);
        Assert.Equal("default", new SettingsStore().LoadOrDefault(path).Settings.ActiveModeId);
    }

    [Fact]
    public void ApplyFailureDoesNotPersistTargetMode()
    {
        var path = Path.Combine(_directory, "settings.json");
        var settings = ModeManagerTests.CreateSettings(includeUserModes: true);
        var store = new SettingsStore();
        store.SaveAtomic(path, settings);
        var handler = new ModeManagerTests.RecordingFeatureHandler(failOnModeId: "profile-1");
        var manager = new ModeManager(settings, new[] { handler });
        var coordinator = new ModeCoordinator(manager, store, settings, path);

        var result = coordinator.CycleNextMode();

        Assert.False(result.Applied);
        Assert.Equal("default", result.ActiveMode.Id);
        Assert.Equal("default", store.LoadOrDefault(path).Settings.ActiveModeId);
    }

    [Fact]
    public void ApplyStartupMode_DoesNotRewriteMigratedSchema1()
    {
        var path = Path.Combine(_directory, "settings.json");
        var originalSettings = AppSettingsDefaults.Create() with { SchemaVersion = 1 };
        var original = JsonSerializer.Serialize(originalSettings);
        File.WriteAllText(path, original);
        var store = new SettingsStore();
        var loaded = store.LoadOrDefault(path);
        var manager = new ModeManager(loaded.Settings, new[] { new ModeManagerTests.RecordingFeatureHandler() });
        var coordinator = new ModeCoordinator(
            manager,
            store,
            loaded.Settings,
            path,
            loaded.RequiresExplicitSave);

        var result = coordinator.ApplyStartupMode();

        Assert.True(result.Applied);
        Assert.False(result.Persisted);
        Assert.Equal(ModeProfile.DefaultId, result.ActiveMode.Id);
        Assert.Equal(original, File.ReadAllText(path));
    }

    [Fact]
    public void ExplicitSaveUpdatesRuntimeAndPersists()
    {
        var path = Path.Combine(_directory, "settings.json");
        var initial = ModeManagerTests.CreateSettings(includeUserModes: false);
        var store = new SettingsStore();
        store.SaveAtomic(path, initial);
        var manager = new ModeManager(initial, new[] { new ModeManagerTests.RecordingFeatureHandler() });
        var coordinator = new ModeCoordinator(manager, store, initial, path);

        var updated = ModeManagerTests.CreateSettings(includeUserModes: true);
        var result = coordinator.UpdateSettingsAfterExplicitSave(updated);

        Assert.True(result.Applied);
        Assert.True(result.Persisted);
        Assert.Equal(3, store.LoadOrDefault(path).Settings.Modes.Count);
        Assert.Equal("profile-1", manager.CycleNext().ActiveMode.Id);
    }

    [Fact]
    public void ExplicitSaveFailureKeepsRuntimeModeAndReportsUnsaved()
    {
        var path = Path.Combine(_directory, "settings.json");
        var initial = ModeManagerTests.CreateSettings(includeUserModes: false);
        var store = new SettingsStore();
        store.SaveAtomic(path, initial);
        var manager = new ModeManager(initial, new[] { new ModeManagerTests.RecordingFeatureHandler() });
        var coordinator = new ModeCoordinator(manager, store, initial, path);
        var updated = ModeManagerTests.CreateSettings(includeUserModes: true);

        ModeSwitchResult result;
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            result = coordinator.UpdateSettingsAfterExplicitSave(updated);
        }

        Assert.True(result.Applied);
        Assert.False(result.Persisted);
        Assert.NotNull(result.Warning);
        Assert.Equal("default", manager.ActiveMode.Id);
        Assert.Equal("default", store.LoadOrDefault(path).Settings.ActiveModeId);
        Assert.Equal("profile-1", manager.CycleNext().ActiveMode.Id);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
