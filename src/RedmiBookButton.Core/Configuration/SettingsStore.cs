using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RedmiBookButton.Core.Configuration;

public sealed record SettingsLoadResult(AppSettings Settings, string? Warning, bool RequiresExplicitSave);

public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    public SettingsLoadResult LoadOrDefault(string path)
    {
        var defaults = AppSettingsDefaults.Create();
        if (string.IsNullOrWhiteSpace(path))
        {
            return new SettingsLoadResult(defaults, "配置路径无效，已使用默认模式。", true);
        }

        if (!File.Exists(path))
        {
            return new SettingsLoadResult(defaults, null, false);
        }

        string json;
        try
        {
            json = File.ReadAllText(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new SettingsLoadResult(defaults, $"无法读取配置，已使用默认模式：{exception.Message}", true);
        }

        try
        {
            var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
            if (settings is null)
            {
                return new SettingsLoadResult(defaults, "配置内容为空，已使用默认模式。", true);
            }

            if (settings.SchemaVersion == 1)
            {
                settings = settings with
                {
                    SchemaVersion = AppSettingsDefaults.CurrentSchemaVersion,
                    ApplicationLaunch = null
                };
            }

            var errors = SettingsValidator.Validate(settings);
            if (errors.Count != 0)
            {
                return new SettingsLoadResult(defaults, string.Join(" ", errors), true);
            }

            return new SettingsLoadResult(settings, null, false);
        }
        catch (JsonException exception)
        {
            return new SettingsLoadResult(defaults, $"配置格式无效，已使用默认模式：{exception.Message}", true);
        }
        catch (NotSupportedException exception)
        {
            return new SettingsLoadResult(defaults, $"配置格式不受支持，已使用默认模式：{exception.Message}", true);
        }
    }

    public void SaveAtomic(string path, AppSettings settings)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(settings);

        var errors = SettingsValidator.Validate(settings);
        if (errors.Count != 0)
        {
            throw new InvalidDataException(string.Join(" ", errors));
        }

        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath)
            ?? throw new InvalidOperationException("配置文件路径必须包含目录。");
        Directory.CreateDirectory(directory);

        var temporaryPath = Path.Combine(directory, $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");
        try
        {
            var json = JsonSerializer.Serialize(settings, JsonOptions);
            File.WriteAllText(temporaryPath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

            if (File.Exists(fullPath))
            {
                File.Replace(temporaryPath, fullPath, destinationBackupFileName: null, ignoreMetadataErrors: true);
            }
            else
            {
                File.Move(temporaryPath, fullPath);
            }
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
        return options;
    }
}
