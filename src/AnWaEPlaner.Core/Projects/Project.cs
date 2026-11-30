using System.Text.Json;

using AnWaEPlaner.Core.Services;

using Microsoft.Extensions.Logging;

namespace AnWaEPlaner.Core.Projects;

/// <summary>The planning of one house: its rooms.</summary>
public sealed class Project
{
    /// <summary>
    /// Schema version this application writes; newer files are not opened. 2: floors, room data and equipment;
    /// 3: distribution board and circuits.
    /// </summary>
    public const int CurrentSchemaVersion = 3;

    /// <summary>Floor that rooms of schema 1, which had no floors, are put on.</summary>
    public const string DefaultFloor = "Erdgeschoss";

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    public string Name { get; set; } = "Mein Haus";

    /// <summary>Address of the building, optional.</summary>
    public string? Address { get; set; }

    /// <summary>Free notes, optional.</summary>
    public string? Notes { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? ModifiedAt { get; set; }

    /// <summary>Floors in their order from bottom to top, for example Keller, Erdgeschoss, Obergeschoss.</summary>
    public List<string> Floors { get; set; } = [DefaultFloor];

    /// <summary>All rooms; <see cref="Room.Floor"/> names the floor, the order within a floor is the list order.</summary>
    public List<Room> Rooms { get; set; } = [];

    /// <summary>The distribution board with its RCDs and circuits.</summary>
    public Board Board { get; set; } = new();

    /// <summary>Box article for the device boxes and the extra flush-mounted boxes; null uses the first box of the catalog.</summary>
    public string? DeviceBoxArticleNumber { get; set; }

    /// <summary>
    /// Completes a project after loading: missing lists are created, schema 1 gets the default floor, and a room on an
    /// unknown floor is put on that floor's name, which is added to <see cref="Floors"/>.
    /// </summary>
    public void Normalize()
    {
        Rooms ??= [];
        Board ??= new Board();
        Board.Rcds ??= [];
        Board.Circuits ??= [];
        Floors = [.. (Floors ?? []).Where(f => !string.IsNullOrWhiteSpace(f)).Distinct(StringComparer.CurrentCultureIgnoreCase)];
        if (Floors.Count == 0)
        {
            Floors.Add(DefaultFloor);
        }

        foreach (Room room in Rooms)
        {
            room.Combinations ??= [];
            room.Equipment ??= [];
            foreach (Combination combination in room.Combinations)
            {
                combination.Fields ??= [];
            }

            if (string.IsNullOrWhiteSpace(room.Floor))
            {
                room.Floor = Floors[0];
            }
            else if (!Floors.Contains(room.Floor, StringComparer.CurrentCultureIgnoreCase))
            {
                Floors.Add(room.Floor);
            }
        }

        SchemaVersion = CurrentSchemaVersion;
    }

    /// <summary>Summary of the project for project lists.</summary>
    public ProjectInfo Info(string path) => new(path, Name, Address, ModifiedAt ?? File.GetLastWriteTime(path), Rooms.Count);
}

/// <summary>A project in a project list.</summary>
public sealed record ProjectInfo(string Path, string Name, string? Address, DateTime ModifiedAt, int RoomCount);

/// <summary>A room with its switch combinations and further equipment.</summary>
public sealed class Room
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Name of the floor (one of <see cref="Project.Floors"/>).</summary>
    public string Floor { get; set; } = string.Empty;

    /// <summary>Room type of the minimum equipment table, for example "Küche"; null when not chosen.</summary>
    public string? RoomType { get; set; }

    /// <summary>Floor area in square metres, when known.</summary>
    public double? AreaM2 { get; set; }

    /// <summary>Switch combinations in the order the user arranged them; the room list and the exports keep it.</summary>
    public List<Combination> Combinations { get; set; } = [];

    /// <summary>
    /// Moves the combination at <paramref name="from"/> so that it ends up at index <paramref name="to"/>.
    /// Returns false and changes nothing when an index is outside the list or both are equal.
    /// </summary>
    public bool MoveCombination(int from, int to)
    {
        if (from == to || from < 0 || to < 0 || from >= Combinations.Count || to >= Combinations.Count)
        {
            return false;
        }

        Combination combination = Combinations[from];
        Combinations.RemoveAt(from);
        Combinations.Insert(to, combination);
        return true;
    }

    /// <summary>Equipment that is not a switch combination: light outlets, TV, telephone, boxes, cables.</summary>
    public List<EquipmentItem> Equipment { get; set; } = [];
}

/// <summary>Kind of a further equipment item.</summary>
public enum EquipmentKind
{
    /// <summary>Light outlet in the ceiling or wall (Leuchtenauslass).</summary>
    LightOutlet,

    /// <summary>Data outlet that is not planned as a switch combination.</summary>
    Network,

    /// <summary>TV/SAT outlet.</summary>
    Tv,

    /// <summary>Telephone outlet.</summary>
    Telephone,

    /// <summary>Flush-mounted box (UP-Dose) in addition to the device boxes of the combinations.</summary>
    FlushBox,

    /// <summary>Cable, in metres.</summary>
    Cable,

    Other,
}

/// <summary>A further equipment item of a room, without catalog article.</summary>
public sealed class EquipmentItem
{
    public EquipmentKind Kind { get; set; }

    /// <summary>What exactly, for example "Deckenauslass Esstisch" or "NYM-J 3×1,5".</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Quantity in pieces, for cables in metres.</summary>
    public decimal Quantity { get; set; } = 1;

    /// <summary>Circuit that supplies the item (<see cref="Circuit.Id"/>), when assigned.</summary>
    public string? CircuitId { get; set; }

    /// <summary>German name of a kind.</summary>
    public static string KindName(EquipmentKind kind) => kind switch
    {
        EquipmentKind.LightOutlet => "Leuchtenauslass",
        EquipmentKind.Network => "Netzwerkanschluss",
        EquipmentKind.Tv => "TV/SAT-Anschluss",
        EquipmentKind.Telephone => "Telefonanschluss",
        EquipmentKind.FlushBox => "UP-Dose",
        EquipmentKind.Cable => "Kabel",
        _ => "Sonstiges",
    };

    /// <summary>Unit of a kind: metres for cables, pieces otherwise.</summary>
    public static string UnitOf(EquipmentKind kind) => kind == EquipmentKind.Cable ? "m" : "Stk.";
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

    /// <summary>Circuit that supplies the device (<see cref="Circuit.Id"/>), when assigned.</summary>
    public string? CircuitId { get; set; }
}

/// <summary>The distribution board: enclosure, residual current devices and circuits.</summary>
public sealed class Board
{
    public string? EnclosureArticleNumber { get; set; }

    public List<RcdSlot> Rcds { get; set; } = [];

    public List<Circuit> Circuits { get; set; } = [];
}

/// <summary>A residual current device in the board; circuits refer to it by <see cref="Id"/>.</summary>
public sealed class RcdSlot
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>Name in the board, for example "FI 1".</summary>
    public string Name { get; set; } = string.Empty;

    public string? ArticleNumber { get; set; }
}

/// <summary>A final circuit: its miniature circuit breaker, RCD, cable and length.</summary>
public sealed class Circuit
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>Name, for example "Steckdosen Küche".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The RCD the circuit is behind (<see cref="RcdSlot.Id"/>), when assigned.</summary>
    public string? RcdId { get; set; }

    public string? BreakerArticleNumber { get; set; }

    /// <summary>Cable type of the cable table, for example "NYM-J 3×1,5".</summary>
    public string? CableType { get; set; }

    /// <summary>Cable length in metres, entered by the user.</summary>
    public decimal? CableLengthM { get; set; }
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

            project.Normalize();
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
