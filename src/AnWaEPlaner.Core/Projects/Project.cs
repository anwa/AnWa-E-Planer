using System.Text.Json;

using AnWaEPlaner.Core.Services;

using Microsoft.Extensions.Logging;

namespace AnWaEPlaner.Core.Projects;

/// <summary>The planning of one house: its rooms.</summary>
public sealed class Project
{
    /// <summary>
    /// Schema version this application writes; newer files are not opened. 2: floors, room data and equipment;
    /// 3: distribution board and circuits; 4: ids of combinations and equipment, wiring of circuits, use of universal
    /// switches.
    /// </summary>
    public const int CurrentSchemaVersion = 4;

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

    /// <summary>Box article for the junction boxes of the wiring; null lists them without article.</summary>
    public string? JunctionBoxArticleNumber { get; set; }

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
        foreach (Circuit circuit in Board.Circuits)
        {
            circuit.Wiring?.Normalize();
        }

        Board.Sort();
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
                combination.Id = NewIdIfEmpty(combination.Id);
            }

            foreach (EquipmentItem item in room.Equipment)
            {
                item.Id = NewIdIfEmpty(item.Id);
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

    private static string NewIdIfEmpty(string? id) => string.IsNullOrWhiteSpace(id) ? Guid.NewGuid().ToString("N") : id;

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
    /// <summary>Key of the item; the wiring of a circuit refers to it.</summary>
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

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
    /// <summary>Key of the combination; the wiring of a circuit refers to it.</summary>
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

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

    /// <summary>
    /// How a universal switch insert (<see cref="Catalog.SwitchKind.OffOrTwoWay"/>) is used: off or two-way switch;
    /// null for other inserts or when not set.
    /// </summary>
    public Catalog.SwitchKind? SwitchUse { get; set; }
}

/// <summary>The distribution board: enclosure, residual current devices and circuits.</summary>
public sealed class Board
{
    public string? EnclosureArticleNumber { get; set; }

    public List<RcdSlot> Rcds { get; set; } = [];

    public List<Circuit> Circuits { get; set; } = [];

    /// <summary>
    /// Puts the RCDs in the order of their designations and the circuits grouped by RCD, in the order of the RCDs, with
    /// the circuits without RCD last; within a group the circuits follow their designations. Equal designations keep
    /// their order.
    /// </summary>
    /// <returns>True when the order changed.</returns>
    public bool Sort()
    {
        List<RcdSlot> rcds = [.. Rcds.OrderBy(r => r.Name, Designation.Comparer)];
        var rank = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < rcds.Count; i++)
        {
            rank.TryAdd(rcds[i].Id, i);
        }

        List<Circuit> circuits = [.. Circuits
            .OrderBy(c => c.RcdId is not null && rank.TryGetValue(c.RcdId, out int r) ? r : int.MaxValue)
            .ThenBy(c => c.Designation, Designation.Comparer)];
        bool changed = !rcds.SequenceEqual(Rcds) || !circuits.SequenceEqual(Circuits);
        Rcds = rcds;
        Circuits = circuits;
        return changed;
    }
}

/// <summary>Designations of devices in the board, for example "FI 1", "F3" or "-Q12".</summary>
public static class Designation
{
    /// <summary>
    /// Compares designations naturally: numbers by their value ("F2" before "F10"), text ignoring case; an empty
    /// designation comes last.
    /// </summary>
    public static IComparer<string?> Comparer { get; } = Comparer<string?>.Create(Compare);

    /// <summary>The next designation after the given ones: the highest trailing number plus one, with its prefix.</summary>
    public static string Next(IEnumerable<string?> existing, string fallbackPrefix)
    {
        string prefix = fallbackPrefix;
        int highest = 0;
        foreach (string? designation in existing)
        {
            string text = designation?.Trim() ?? string.Empty;
            int start = text.Length;
            while (start > 0 && char.IsAsciiDigit(text[start - 1]))
            {
                start--;
            }

            if (start < text.Length && int.TryParse(text[start..], out int number) && number >= highest)
            {
                highest = number;
                prefix = text[..start];
            }
        }

        return $"{prefix}{highest + 1}";
    }

    private static int Compare(string? a, string? b)
    {
        string x = a?.Trim() ?? string.Empty;
        string y = b?.Trim() ?? string.Empty;
        if (x.Length == 0 || y.Length == 0)
        {
            return (x.Length == 0).CompareTo(y.Length == 0);
        }

        int i = 0, j = 0;
        while (i < x.Length && j < y.Length)
        {
            if (char.IsAsciiDigit(x[i]) && char.IsAsciiDigit(y[j]))
            {
                int si = i, sj = j;
                while (i < x.Length && char.IsAsciiDigit(x[i]))
                {
                    i++;
                }

                while (j < y.Length && char.IsAsciiDigit(y[j]))
                {
                    j++;
                }

                string nx = x[si..i].TrimStart('0'), ny = y[sj..j].TrimStart('0');
                int byNumber = nx.Length != ny.Length ? nx.Length.CompareTo(ny.Length) : string.CompareOrdinal(nx, ny);
                if (byNumber != 0)
                {
                    return byNumber;
                }
            }
            else
            {
                int si = i, sj = j;
                while (i < x.Length && !char.IsAsciiDigit(x[i]))
                {
                    i++;
                }

                while (j < y.Length && !char.IsAsciiDigit(y[j]))
                {
                    j++;
                }

                int byText = string.Compare(x[si..i], y[sj..j], StringComparison.CurrentCultureIgnoreCase);
                if (byText != 0)
                {
                    return byText;
                }
            }
        }

        return (x.Length - i).CompareTo(y.Length - j);
    }

    /// <summary>Designation and name for lists and findings, for example "F3 Steckdosen Küche".</summary>
    public static string Label(string? designation, string? name, string fallback)
    {
        string label = $"{designation?.Trim()} {name?.Trim()}".Trim();
        return label.Length == 0 ? fallback : label;
    }
}

/// <summary>A residual current device in the board; circuits refer to it by <see cref="Id"/>.</summary>
public sealed class RcdSlot
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>Designation in the board, for example "FI 1" (stored as Name, as before).</summary>
    public string Name { get; set; } = string.Empty;

    public string? ArticleNumber { get; set; }
}

/// <summary>A final circuit: its miniature circuit breaker, RCD, cable and length.</summary>
public sealed class Circuit
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>Designation of the MCB in the board, for example "F3"; empty when not set.</summary>
    public string Designation { get; set; } = string.Empty;

    /// <summary>Name, for example "Steckdosen Küche".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Designation and name, for example "F3 Steckdosen Küche".</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string Label => Projects.Designation.Label(Designation, Name, "Stromkreis");

    /// <summary>The RCD the circuit is behind (<see cref="RcdSlot.Id"/>), when assigned.</summary>
    public string? RcdId { get; set; }

    public string? BreakerArticleNumber { get; set; }

    /// <summary>Cable type of the cable table, for example "NYM-J 3×1,5".</summary>
    public string? CableType { get; set; }

    /// <summary>Cable length in metres, entered by the user; replaced by the sections of the wiring when they have lengths.</summary>
    public decimal? CableLengthM { get; set; }

    /// <summary>The wiring as the user planned it; null until the user edits it.</summary>
    public CircuitWiring? Wiring { get; set; }

    /// <summary>
    /// The cable of the circuit per cable type: the sections of the wiring when they have lengths (a section without
    /// cable type uses the cable type of the circuit), otherwise the cable type and length of the circuit.
    /// </summary>
    public IReadOnlyList<(string CableType, decimal LengthM)> CableRuns()
    {
        if (Wiring is { HasLengths: true } wiring)
        {
            return [.. wiring.Sections
                .Where(s => s.LengthM is > 0)
                .Select(s => (Type: (s.CableType ?? CableType)?.Trim(), Length: s.LengthM!.Value))
                .Where(r => !string.IsNullOrWhiteSpace(r.Type))
                .GroupBy(r => r.Type!, StringComparer.CurrentCultureIgnoreCase)
                .Select(g => (g.Key, g.Sum(r => r.Length)))];
        }

        return !string.IsNullOrWhiteSpace(CableType) && CableLengthM is > 0 and { } length ? [(CableType.Trim(), length)] : [];
    }

    /// <summary>Total length of the sections of the wiring, when they have lengths.</summary>
    public decimal? WiringLengthM => Wiring is { HasLengths: true } wiring ? wiring.Sections.Sum(s => s.LengthM ?? 0) : null;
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
