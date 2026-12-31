using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskbarGhost.Models;

namespace TaskbarGhost.Services;

public sealed class ConfigurationService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public ConfigurationService(string? configFilePath = null)
    {
        ConfigFilePath = string.IsNullOrWhiteSpace(configFilePath)
            ? GetDefaultConfigPath()
            : configFilePath;
    }

    public string ConfigFilePath { get; }

    public static string GetDefaultConfigPath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(appData, "TaskbarGhost", "config.json");
    }

    public AppSettings Load()
    {
        if (!File.Exists(ConfigFilePath))
        {
            return new AppSettings();
        }

        try
        {
            var json = File.ReadAllText(ConfigFilePath);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
            settings.Normalize();
            return settings;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            TryBackupFile("corrupt");
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.Normalize();

        var directory = Path.GetDirectoryName(ConfigFilePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempPath = $"{ConfigFilePath}.{Guid.NewGuid():N}.tmp";
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        try
        {
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, ConfigFilePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                try
                {
                    File.Delete(tempPath);
                }
                catch (IOException)
                {
                }
            }
        }
    }

    public AppSettings Reset()
    {
        TryBackupFile("backup");
        var fresh = new AppSettings();
        Save(fresh);
        return fresh;
    }

    private void TryBackupFile(string suffix)
    {
        if (!File.Exists(ConfigFilePath))
        {
            return;
        }

        try
        {
            var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
            var backupPath = $"{ConfigFilePath}.{suffix}.{timestamp}";
            File.Copy(ConfigFilePath, backupPath, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }
}
