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
    /// <summary>Theme of the windows.</summary>
    public AppTheme Theme { get; set; } = AppTheme.System;

    /// <summary>Widths of the resizable panes in device-independent pixels, by pane name.</summary>
    public Dictionary<string, double> PaneWidths { get; set; } = [];

    /// <summary>Paths of the most recently opened projects, the last one first.</summary>
    public List<string> RecentProjects { get; set; } = [];

    /// <summary>Maximum number of <see cref="RecentProjects"/>.</summary>
    public const int MaxRecentProjects = 5;

    /// <summary>Puts a project first in <see cref="RecentProjects"/> and keeps at most <see cref="MaxRecentProjects"/>.</summary>
    public void AddRecentProject(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        RecentProjects ??= [];
        RecentProjects.RemoveAll(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase));
        RecentProjects.Insert(0, path);
        if (RecentProjects.Count > MaxRecentProjects)
        {
            RecentProjects.RemoveRange(MaxRecentProjects, RecentProjects.Count - MaxRecentProjects);
        }
    }
}

/// <summary>Folder of the per-user data: settings, logs and projects.</summary>
public interface IUserDataLocation
{
    string DirectoryPath { get; }
}

/// <summary>
/// <c>%LOCALAPPDATA%\AnWa-E-Planer</c>, or the folder in the environment variable <see cref="OverrideVariable"/>, which
/// tests and development runs use so that they never touch the user's data.
/// </summary>
public sealed class UserDataLocation : IUserDataLocation
{
    public const string OverrideVariable = "ANWA_E_PLANER_DATA";

    public string DirectoryPath { get; } = Environment.GetEnvironmentVariable(OverrideVariable) is { Length: > 0 } folder
        ? Path.GetFullPath(folder)
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppInfo.Product);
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
            return JsonFile.Read<AppSettings>(SettingsFilePath) ?? new AppSettings();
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
            JsonFile.WriteAtomically(SettingsFilePath, settings);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "The settings file {Path} could not be written.", SettingsFilePath);
            return false;
        }
    }
}
