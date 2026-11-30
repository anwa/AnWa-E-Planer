using System.Text.Json;

using AnWaEPlaner.Core.Catalog;
using AnWaEPlaner.Core.Projects;
using AnWaEPlaner.Core.Services;

using Microsoft.Extensions.Logging;

namespace AnWaEPlaner.Core.Planning;

/// <summary>
/// One row of the minimum equipment table: the minimum numbers for a room type up to a floor area. Values are entered
/// or confirmed by the user from the standard; null means "not set" and is not checked.
/// </summary>
public sealed class MinimumRow
{
    public string RoomType { get; set; } = string.Empty;

    /// <summary>The row applies up to this floor area in m² (inclusive); null applies to every larger area.</summary>
    public double? UpToAreaM2 { get; set; }

    public int? Sockets { get; set; }

    public int? LightOutlets { get; set; }

    public int? Data { get; set; }

    public int? Tv { get; set; }

    public int? Telephone { get; set; }
}

/// <summary>Minimum equipment per room type, for example after DIN 18015-2.</summary>
public sealed class MinimumEquipmentTable
{
    /// <summary>Standard and edition the values come from.</summary>
    public string? Source { get; set; }

    /// <summary>True when the user has checked the values against the standard.</summary>
    public bool Confirmed { get; set; }

    public List<MinimumRow> Rows { get; set; } = [];

    /// <summary>The room types in the order of their first row.</summary>
    public IReadOnlyList<string> RoomTypes => [.. Rows.Select(r => r.RoomType).Where(t => !string.IsNullOrWhiteSpace(t)).Distinct(StringComparer.CurrentCultureIgnoreCase)];

    /// <summary>Problems that make the table unusable; empty when it is valid.</summary>
    public IReadOnlyList<string> Validate()
    {
        var problems = new List<string>();
        foreach (MinimumRow row in Rows)
        {
            string name = string.IsNullOrWhiteSpace(row.RoomType) ? "(ohne Raumart)" : row.RoomType;
            if (string.IsNullOrWhiteSpace(row.RoomType))
            {
                problems.Add("Eine Zeile hat keine Raumart.");
            }

            if (row.UpToAreaM2 is <= 0)
            {
                problems.Add($"{name}: die Fläche „bis“ muss größer als 0 sein.");
            }

            if (new[] { row.Sockets, row.LightOutlets, row.Data, row.Tv, row.Telephone }.Any(v => v is < 0))
            {
                problems.Add($"{name}: Anzahlen dürfen nicht negativ sein.");
            }
        }

        foreach (IGrouping<string, MinimumRow> type in Rows.GroupBy(r => r.RoomType, StringComparer.CurrentCultureIgnoreCase))
        {
            if (type.Count(r => r.UpToAreaM2 is null) > 1 || type.GroupBy(r => r.UpToAreaM2).Any(g => g.Count() > 1))
            {
                problems.Add($"{type.Key}: zwei Zeilen gelten für dieselbe Fläche.");
            }
        }

        return problems;
    }
}

/// <summary>Loads the minimum equipment table: the user's copy, otherwise the shipped one.</summary>
public interface IMinimumEquipmentStore
{
    MinimumEquipmentTable Table { get; }

    /// <summary>True when the table is the user's copy.</summary>
    bool IsOwn { get; }

    event EventHandler? Changed;

    void Load();

    /// <summary>Saves the user's copy atomically; false when the file could not be written.</summary>
    bool Save(MinimumEquipmentTable table);
}

/// <summary>
/// The shipped table <c>Data\MinimumEquipment\din-18015-2.json</c> lists room types without values; the user enters and
/// confirms the values, which are saved in <c>%LOCALAPPDATA%\AnWa-E-Planer\minimum-equipment.json</c>.
/// </summary>
public sealed class MinimumEquipmentStore(ILogger<MinimumEquipmentStore> logger, IUserDataLocation userData) : IMinimumEquipmentStore
{
    public const string FileName = "minimum-equipment.json";

    private readonly string _shippedPath = Path.Combine(AppContext.BaseDirectory, "Data", "MinimumEquipment", "din-18015-2.json");
    private readonly string _ownPath = Path.Combine(userData.DirectoryPath, FileName);

    public MinimumEquipmentTable Table { get; private set; } = new();

    public bool IsOwn { get; private set; }

    public event EventHandler? Changed;

    public void Load()
    {
        IsOwn = File.Exists(_ownPath);
        Table = Read(IsOwn ? _ownPath : _shippedPath) ?? (IsOwn ? Read(_shippedPath) : null) ?? new MinimumEquipmentTable();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public bool Save(MinimumEquipmentTable table)
    {
        ArgumentNullException.ThrowIfNull(table);
        if (table.Validate().Count > 0)
        {
            throw new ArgumentException("The table is not valid.", nameof(table));
        }

        try
        {
            JsonFile.WriteAtomically(_ownPath, table);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogError(ex, "The minimum equipment table {Path} could not be written.", _ownPath);
            return false;
        }

        Table = table;
        IsOwn = true;
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private MinimumEquipmentTable? Read(string path)
    {
        try
        {
            return File.Exists(path) ? JsonFile.Read<MinimumEquipmentTable>(path) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            logger.LogError(ex, "The minimum equipment table {Path} could not be read.", path);
            return null;
        }
    }
}

/// <summary>State of one requirement; the names match the status kinds of the design library (others are neutral).</summary>
public enum RequirementState
{
    NotSet,
    Ok,
    Warning,
}

/// <summary>One line of the room check: planned against required.</summary>
public sealed record RequirementLine(string Label, int? Required, decimal Planned, RequirementState State)
{
    public string RequiredText => Required?.ToString(System.Globalization.CultureInfo.CurrentCulture) ?? "–";
}

/// <summary>Result of the minimum equipment check of a room.</summary>
public sealed record RoomRequirementResult(IReadOnlyList<RequirementLine> Lines, string? Note)
{
    public RequirementState State => Lines.Any(l => l.State == RequirementState.Warning) ? RequirementState.Warning
        : Lines.Any(l => l.State == RequirementState.Ok) ? RequirementState.Ok : RequirementState.NotSet;
}

/// <summary>Counts the equipment of a room and compares it with the minimum equipment table.</summary>
public static class RoomRequirementCheck
{
    public static RoomRequirementResult Check(Room room, MinimumEquipmentTable table, ICatalogStore catalog)
    {
        ArgumentNullException.ThrowIfNull(room);
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(catalog);

        decimal Outlets(DeviceFunction function) => room.Combinations.SelectMany(c => c.Fields)
            .Select(f => catalog.Find(f.InsertArticleNumber))
            .Where(a => a is { Kind: ArticleKind.Insert } && a.Function == function)
            .Sum(a => (decimal)(a!.Outlets ?? 1));
        decimal Items(EquipmentKind kind) => room.Equipment.Where(e => e.Kind == kind).Sum(e => e.Quantity);

        (string Label, decimal Planned, Func<MinimumRow, int?> Required)[] quantities =
        [
            ("Steckdosen", Outlets(DeviceFunction.Socket), r => r.Sockets),
            ("Leuchtenauslässe", Items(EquipmentKind.LightOutlet), r => r.LightOutlets),
            ("Datenanschlüsse", Outlets(DeviceFunction.Data) + Items(EquipmentKind.Network), r => r.Data),
            ("TV/SAT-Anschlüsse", Items(EquipmentKind.Tv), r => r.Tv),
            ("Telefonanschlüsse", Items(EquipmentKind.Telephone), r => r.Telephone),
        ];

        (MinimumRow? row, string? note) = FindRow(room, table);
        if (note is null && !table.Confirmed)
        {
            note = "Die Werte der Tabelle sind nicht bestätigt.";
        }

        List<RequirementLine> lines = [.. quantities.Select(q =>
        {
            int? required = row is null ? null : q.Required(row);
            RequirementState state = required is null ? RequirementState.NotSet
                : q.Planned >= required ? RequirementState.Ok : RequirementState.Warning;
            return new RequirementLine(q.Label, required, q.Planned, state);
        })];
        return new RoomRequirementResult(lines, note);
    }

    private static (MinimumRow? Row, string? Note) FindRow(Room room, MinimumEquipmentTable table)
    {
        if (string.IsNullOrWhiteSpace(room.RoomType))
        {
            return (null, "Keine Raumart gewählt.");
        }

        List<MinimumRow> rows = [.. table.Rows
            .Where(r => string.Equals(r.RoomType, room.RoomType, StringComparison.CurrentCultureIgnoreCase))
            .OrderBy(r => r.UpToAreaM2 ?? double.MaxValue)];
        if (rows.Count == 0)
        {
            return (null, $"Die Raumart „{room.RoomType}“ steht nicht in der Tabelle.");
        }

        if (rows.Count == 1 && rows[0].UpToAreaM2 is null)
        {
            return (rows[0], null);
        }

        if (room.AreaM2 is not { } area)
        {
            return (null, "Die Werte hängen von der Fläche ab; bitte die Fläche eintragen.");
        }

        MinimumRow? row = rows.FirstOrDefault(r => r.UpToAreaM2 is null || area <= r.UpToAreaM2);
        return row is null ? (null, $"Für {area:0.##} m² enthält die Tabelle keine Zeile.") : (row, null);
    }
}
