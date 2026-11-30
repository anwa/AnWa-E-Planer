using System.Text.Json;

using AnWaEPlaner.Core.Services;

using Microsoft.Extensions.Logging;

namespace AnWaEPlaner.Core.Projects;

/// <summary>The planning of one house: its rooms.</summary>
public sealed class Project
{
    /// <summary>Schema version this application writes; newer files are not opened.</summary>
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    public string Name { get; set; } = "Mein Haus";

    /// <summary>Address of the building, optional.</summary>
    public string? Address { get; set; }

    /// <summary>Free notes, optional.</summary>
    public string? Notes { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? ModifiedAt { get; set; }

    public List<Room> Rooms { get; set; } = [];

    /// <summary>Summary of the project for project lists.</summary>
    public ProjectInfo Info(string path) => new(path, Name, Address, ModifiedAt ?? File.GetLastWriteTime(path), Rooms.Count);
}

/// <summary>A project in a project list.</summary>
public sealed record ProjectInfo(string Path, string Name, string? Address, DateTime ModifiedAt, int RoomCount);

/// <summary>A room with its switch combinations.</summary>
public sealed class Room
{
    public string Name { get; set; } = string.Empty;

    public List<Combination> Combinations { get; set; } = [];
}

/// <summary>
/// One installation point: a frame with as many fields as it has gangs; each field holds an insert and, unless the
/// insert brings its own cover, a cover.
/// </summary>
public sealed class Combination
{
    /// <summary>Position in the room, for example "Tür links".</summary>
    public string Location { get; set; } = string.Empty;

    public string? FrameArticleNumber { get; set; }

    public List<Field> Fields { get; set; } = [];
}

/// <summary>One gang of a frame.</summary>
public sealed class Field
{
    public string? InsertArticleNumber { get; set; }

    public string? CoverArticleNumber { get; set; }
}

/// <summary>Project files: one JSON file per project in the projects folder.</summary>
public interface IProjectService
{
    /// <summary>Folder of the project files.</summary>
    string DirectoryPath { get; }

    /// <summary>All readable projects in the folder, the most recently changed first.</summary>
    IReadOnlyList<ProjectInfo> List();

    /// <exception cref="IOException">The file cannot be read or is no project; the message is meant for the user.</exception>
    Project Load(string path);

    /// <summary>Saves a new project into a new file named after the project and returns its path.</summary>
    /// <exception cref="IOException">The file cannot be written.</exception>
    string Create(Project project);

    /// <summary>Saves the project atomically and sets its modification time; false when the file could not be written.</summary>
    bool Save(string path, Project project);
}

/// <summary>
/// Stores projects as JSON files in <c>%LOCALAPPDATA%\AnWa-E-Planer\Projects</c>; files are written atomically.
/// </summary>
public sealed class ProjectService : IProjectService
{
    public const string FolderName = "Projects";

    private readonly ILogger<ProjectService> _logger;

    public ProjectService(ILogger<ProjectService> logger, IUserDataLocation userData)
    {
        ArgumentNullException.ThrowIfNull(userData);
        _logger = logger;
        DirectoryPath = Path.Combine(userData.DirectoryPath, FolderName);
    }

    public string DirectoryPath { get; }

    public IReadOnlyList<ProjectInfo> List()
    {
        if (!Directory.Exists(DirectoryPath))
        {
            return [];
        }

        var result = new List<ProjectInfo>();
        foreach (string file in Directory.EnumerateFiles(DirectoryPath, "*.json"))
        {
            try
            {
                result.Add(Load(file).Info(file));
            }
            catch (IOException ex)
            {
                _logger.LogWarning(ex, "Project file {Path} skipped.", file);
            }
        }

        return [.. result.OrderByDescending(p => p.ModifiedAt)];
    }

    public Project Load(string path)
    {
        try
        {
            Project? project = JsonFile.Read<Project>(path);
            if (project is null || string.IsNullOrWhiteSpace(project.Name))
            {
                throw new InvalidDataException("Die Datei enthält keinen Projektnamen.");
            }

            if (project.SchemaVersion > Project.CurrentSchemaVersion)
            {
                throw new InvalidDataException($"Das Projekt wurde mit einer neueren Version gespeichert (Schema {project.SchemaVersion}).");
            }

            project.Rooms ??= [];
            foreach (Room room in project.Rooms)
            {
                room.Combinations ??= [];
                foreach (Combination combination in room.Combinations)
                {
                    combination.Fields ??= [];
                }
            }

            return project;
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException or UnauthorizedAccessException or NotSupportedException or FileNotFoundException or DirectoryNotFoundException)
        {
            throw new IOException($"Das Projekt {Path.GetFileName(path)} kann nicht gelesen werden: {ex.Message}", ex);
        }
    }

    public string Create(Project project)
    {
        ArgumentNullException.ThrowIfNull(project);
        Directory.CreateDirectory(DirectoryPath);
        string baseName = FileNameOf(project.Name);
        string path = Path.Combine(DirectoryPath, baseName + ".json");
        for (int i = 2; File.Exists(path); i++)
        {
            path = Path.Combine(DirectoryPath, $"{baseName} ({i}).json");
        }

        project.CreatedAt ??= DateTime.Now;
        if (!Save(path, project))
        {
            throw new IOException($"Das Projekt konnte nicht in {path} gespeichert werden.");
        }

        _logger.LogInformation("Project {Name} created in {Path}.", project.Name, path);
        return path;
    }

    public bool Save(string path, Project project)
    {
        ArgumentNullException.ThrowIfNull(project);
        try
        {
            project.ModifiedAt = DateTime.Now;
            JsonFile.WriteAtomically(path, project);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _logger.LogError(ex, "The project {Path} could not be written.", path);
            return false;
        }
    }

    /// <summary>A file name from a project name, without characters Windows does not allow.</summary>
    public static string FileNameOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        char[] invalid = Path.GetInvalidFileNameChars();
        string clean = new string([.. name.Select(c => invalid.Contains(c) ? '_' : c)]).Trim().TrimEnd('.');
        return clean.Length == 0 ? "Projekt" : clean;
    }
}
