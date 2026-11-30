using System.Text.Json;

using AnWaEPlaner.Core.Services;

using Microsoft.Extensions.Logging;

namespace AnWaEPlaner.Core.Projects;

/// <summary>The planning of one house: its rooms.</summary>
public sealed class Project
{
    public int SchemaVersion { get; set; } = 1;

    public string Name { get; set; } = "Mein Haus";

    public List<Room> Rooms { get; set; } = [];
}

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

/// <summary>Loads and saves the project file.</summary>
public interface IProjectService
{
    /// <summary>Path of the project file.</summary>
    string ProjectPath { get; }

    /// <summary>The saved project, an empty project when none exists yet; throws when the file cannot be read.</summary>
    Project Load();

    /// <summary>Writes the project atomically; false when the file could not be written.</summary>
    bool Save(Project project);
}

/// <summary><c>%LOCALAPPDATA%\AnWa-E-Planer\Projects\Projekt.json</c>.</summary>
public sealed class ProjectService(ILogger<ProjectService> logger, IUserDataLocation userData) : IProjectService
{
    public string ProjectPath { get; } = Path.Combine(userData.DirectoryPath, "Projects", "Projekt.json");

    public Project Load()
    {
        if (!File.Exists(ProjectPath))
        {
            return new Project();
        }

        Project project = JsonFile.Read<Project>(ProjectPath) ?? new Project();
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

    public bool Save(Project project)
    {
        ArgumentNullException.ThrowIfNull(project);
        try
        {
            JsonFile.WriteAtomically(ProjectPath, project);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            logger.LogError(ex, "The project {Path} could not be written.", ProjectPath);
            return false;
        }
    }
}
