using System.Text.Encodings.Web;
using System.Text.Json;

using Microsoft.Extensions.Logging;

namespace AnWaEPlaner.Core.Services;

/// <summary>Theme of the application windows.</summary>
public enum AppTheme
{
    /// <summary>Follows the Windows app theme, also when it changes while the application runs.</summary>
    System,

    Light,

    Dark,
}

/// <summary>User settings, stored in <c>settings.json</c> in the per-user data folder.</summary>
public sealed class AppSettings
{
    /// <summary>"de" or "en"; null follows the Windows display language.</summary>
    public string? Language { get; set; }

    /// <summary>Theme of the windows.</summary>
    public AppTheme Theme { get; set; } = AppTheme.System;
}

/// <summary>Folder of the per-user data: settings, logs and projects.</summary>
public interface IUserDataLocation
{
    string DirectoryPath { get; }
}

/// <summary><c>%LOCALAPPDATA%\AnWa-E-Planer</c>.</summary>
public sealed class UserDataLocation : IUserDataLocation
{
    public string DirectoryPath { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppInfo.Product);
}

public interface ISettingsService
{
    /// <summary>Full path of the settings file.</summary>
    string SettingsFilePath { get; }

    /// <summary>The saved settings, or the defaults when the file is missing or cannot be read.</summary>
    AppSettings Load();

    /// <summary>Writes the settings atomically; false when the file could not be written.</summary>
    bool Save(AppSettings settings);
}

/// <summary>
/// Stores the user settings in <c>settings.json</c> in the per-user data folder. The file is written atomically
/// (temporary file, then replace), so that an interrupted write never leaves a broken file.
/// </summary>
public sealed class SettingsService : ISettingsService
{
    public const string FileName = "settings.json";

    private static readonly JsonSerializerOptions s_jsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
    };

    private readonly ILogger<SettingsService> _logger;

    public SettingsService(ILogger<SettingsService> logger, IUserDataLocation location)
    {
        ArgumentNullException.ThrowIfNull(location);
        _logger = logger;
        SettingsFilePath = Path.Combine(location.DirectoryPath, FileName);
    }

    public string SettingsFilePath { get; }

    public AppSettings Load()
    {
        if (!File.Exists(SettingsFilePath))
        {
            return new AppSettings();
        }

        try
        {
            using FileStream stream = File.OpenRead(SettingsFilePath);
            return JsonSerializer.Deserialize<AppSettings>(stream, s_jsonOptions) ?? new AppSettings();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _logger.LogError(ex, "The settings file {Path} could not be read; the defaults are used.", SettingsFilePath);
            return new AppSettings();
        }
    }

    public bool Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsFilePath)!);
            string temp = SettingsFilePath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(settings, s_jsonOptions));
            File.Move(temp, SettingsFilePath, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "The settings file {Path} could not be written.", SettingsFilePath);
            return false;
        }
    }
}
