using System.Text.Json;

using AnWaEPlaner.Core.Catalog;
using AnWaEPlaner.Core.Projects;
using AnWaEPlaner.Core.Services;

using Microsoft.Extensions.Logging;

namespace AnWaEPlaner.Core.Planning;

/// <summary>A cable type and the highest breaker rating the user allows for it.</summary>
public sealed class CableRow
{
    /// <summary>Cable type, for example "NYM-J 3×1,5".</summary>
    public string CableType { get; set; } = string.Empty;

    /// <summary>Highest rated current of the MCB in ampere for this cable and the usual laying method; null when not set.</summary>
    public decimal? MaxBreakerA { get; set; }
}

/// <summary>
/// Cable types with the highest breaker rating, entered and confirmed by the user from the standards
/// (current-carrying capacity for the laying method used).
/// </summary>
public sealed class CableTable
{
    public string? Source { get; set; }

    public bool Confirmed { get; set; }

    public List<CableRow> Rows { get; set; } = [];

    public IReadOnlyList<string> CableTypes => [.. Rows.Select(r => r.CableType).Where(t => !string.IsNullOrWhiteSpace(t)).Distinct(StringComparer.CurrentCultureIgnoreCase)];

    public CableRow? Find(string? cableType)
        => cableType is null ? null : Rows.FirstOrDefault(r => string.Equals(r.CableType, cableType, StringComparison.CurrentCultureIgnoreCase));

    public IReadOnlyList<string> Validate()
    {
        var problems = new List<string>();
        if (Rows.Any(r => string.IsNullOrWhiteSpace(r.CableType)))
        {
            problems.Add("Eine Zeile hat keinen Kabeltyp.");
        }

        if (Rows.Any(r => r.MaxBreakerA is <= 0))
        {
            problems.Add("Der höchste LS-Nennstrom muss größer als 0 sein.");
        }

        if (Rows.GroupBy(r => r.CableType.Trim(), StringComparer.CurrentCultureIgnoreCase).Any(g => g.Count() > 1))
        {
            problems.Add("Ein Kabeltyp steht doppelt in der Tabelle.");
        }

        return problems;
    }
}

/// <summary>A table that ships with the application and is replaced by the user's copy once the user saves it.</summary>
public interface IUserTableStore<T>
    where T : class, new()
{
    T Table { get; }

    bool IsOwn { get; }

    event EventHandler? Changed;

    void Load();

    bool Save(T table);
}

/// <summary>
/// Reads the user's copy of a table from the per-user folder, otherwise the shipped file next to the executable; saves
/// only the user's copy, atomically.
/// </summary>
public class UserTableStore<T>(ILogger logger, string shippedPath, string ownPath) : IUserTableStore<T>
    where T : class, new()
{
    public T Table { get; private set; } = new();

    public bool IsOwn { get; private set; }

    public event EventHandler? Changed;

    public void Load()
    {
        IsOwn = File.Exists(ownPath);
        Table = Read(IsOwn ? ownPath : shippedPath) ?? (IsOwn ? Read(shippedPath) : null) ?? new T();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public bool Save(T table)
    {
        ArgumentNullException.ThrowIfNull(table);
        try
        {
            JsonFile.WriteAtomically(ownPath, table);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogError(ex, "The table {Path} could not be written.", ownPath);
            return false;
        }

        Table = table;
        IsOwn = true;
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private T? Read(string path)
    {
        try
        {
            return File.Exists(path) ? JsonFile.Read<T>(path) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            logger.LogError(ex, "The table {Path} could not be read.", path);
            return null;
        }
    }
}

/// <summary>The cable table store: <c>Data\Cables\cables.json</c> and <c>%LOCALAPPDATA%\AnWa-E-Planer\cables.json</c>.</summary>
public interface ICableTableStore : IUserTableStore<CableTable>;

public sealed class CableTableStore(ILogger<CableTableStore> logger, IUserDataLocation userData)
    : UserTableStore<CableTable>(logger, Path.Combine(AppContext.BaseDirectory, "Data", "Cables", "cables.json"), Path.Combine(userData.DirectoryPath, FileName)),
      ICableTableStore
{
    public const string FileName = "cables.json";
}

/// <summary>The checked state of a circuit or the board.</summary>
public sealed record BoardIssue(CheckState State, string Text, string? CircuitId = null);

/// <summary>Result of the board check: findings and the module use of the enclosure.</summary>
public sealed record BoardResult(IReadOnlyList<BoardIssue> Issues, int UsedModules, int? AvailableModules, int UnknownWidths)
{
    public CheckState State => Issues.Count == 0 ? CheckState.Ok : Issues.Max(i => i.State);

    public IEnumerable<BoardIssue> Of(string circuitId) => Issues.Where(i => i.CircuitId == circuitId);
}

/// <summary>
/// Checks the board: enclosure and its modules, an MCB and an RCD per circuit, the poles of RCD and MCB, and the MCB
/// rating against the user's cable table. This class owns these rules.
/// </summary>
public static class BoardChecker
{
    public static BoardResult Check(Project project, ICatalogStore catalog, CableTable cables)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(cables);
        Board board = project.Board;
        var issues = new List<BoardIssue>();

        Article? enclosure = catalog.Find(board.EnclosureArticleNumber);
        if (board.EnclosureArticleNumber is null)
        {
            issues.Add(new(CheckState.Warning, "Kein Verteiler gewählt."));
        }
        else if (enclosure is not { Kind: ArticleKind.Enclosure })
        {
            issues.Add(new(CheckState.Error, $"Der Verteiler {board.EnclosureArticleNumber} ist nicht im Katalog."));
            enclosure = null;
        }

        var devices = new List<Article?>();
        foreach (RcdSlot rcd in board.Rcds)
        {
            Article? article = catalog.Find(rcd.ArticleNumber);
            if (article is not { Kind: ArticleKind.Rcd })
            {
                issues.Add(new(CheckState.Error, $"{Name(rcd.Name, "FI")}: kein FI-Schutzschalter gewählt."));
            }

            devices.Add(article);
        }

        foreach (Circuit circuit in board.Circuits)
        {
            devices.Add(CheckCircuit(circuit, board, catalog, cables, issues));

            // A planned wiring must reach every device of the circuit, also those assigned after it was drawn.
            if (circuit.Wiring is not null
                && CircuitDiagram.Build(project, catalog, circuit).Wiring is { } wiring
                && wiring.Nodes.Any(n => n.Kind == WiringNodeKind.Point && !wiring.IsConnected(n.Id)))
            {
                issues.Add(new(CheckState.Warning, $"{circuit.Label}: in der Verdrahtung sind nicht alle Geräte angeschlossen.", circuit.Id));
            }
        }

        List<Article> known = [.. devices.OfType<Article>()];
        int used = known.Sum(d => d.ModuleWidth ?? 0);
        int unknown = known.Count(d => d.ModuleWidth is null);
        if (enclosure?.Modules is { } available && used > available)
        {
            issues.Add(new(CheckState.Error, $"Die Geräte brauchen {used} TE, der Verteiler {enclosure.Type} hat {available} TE."));
        }

        if (unknown > 0)
        {
            issues.Add(new(CheckState.Warning, $"Bei {unknown} Gerät(en) ist die Breite in TE nicht bekannt; die Belegung ist unvollständig."));
        }

        if (!cables.Confirmed && board.Circuits.Count > 0)
        {
            issues.Add(new(CheckState.Warning, "Die Kabeltabelle ist nicht bestätigt."));
        }

        return new BoardResult(issues, used, enclosure?.Modules, unknown);
    }

    private static Article? CheckCircuit(Circuit circuit, Board board, ICatalogStore catalog, CableTable cables, List<BoardIssue> issues)
    {
        string name = circuit.Label;
        void Add(CheckState state, string text) => issues.Add(new(state, $"{name}: {text}", circuit.Id));

        Article? breaker = catalog.Find(circuit.BreakerArticleNumber);
        if (breaker is not { Kind: ArticleKind.Mcb })
        {
            Add(CheckState.Error, "kein LS-Schalter gewählt.");
            breaker = null;
        }

        RcdSlot? rcd = board.Rcds.FirstOrDefault(r => r.Id == circuit.RcdId);
        if (rcd is null)
        {
            Add(CheckState.Warning, "keinem FI zugeordnet.");
        }
        else if (breaker?.Poles is { } breakerPoles && catalog.Find(rcd.ArticleNumber)?.Poles is { } rcdPoles && breakerPoles > 1 && rcdPoles < 4)
        {
            Add(CheckState.Error, $"der {breakerPoles}-polige LS braucht einen 4-poligen FI, {rcd.Name} ist {rcdPoles}-polig.");
        }

        if (string.IsNullOrWhiteSpace(circuit.CableType))
        {
            Add(CheckState.Warning, "kein Kabel gewählt.");
        }

        // The cable of the circuit and every other cable type of its wiring is checked against the MCB.
        IEnumerable<string> types = new[] { circuit.CableType }
            .Concat(circuit.Wiring?.Sections.Select(s => s.CableType) ?? [])
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t!.Trim())
            .Distinct(StringComparer.CurrentCultureIgnoreCase);
        foreach (string type in types)
        {
            if (cables.Find(type) is not { } cable)
            {
                Add(CheckState.Warning, $"{type} steht nicht in der Kabeltabelle.");
            }
            else if (cable.MaxBreakerA is not { } max)
            {
                Add(CheckState.Warning, $"für {type} ist in der Kabeltabelle kein höchster LS-Nennstrom eingetragen.");
            }
            else if (breaker?.RatedCurrentA is { } rated && rated > max)
            {
                Add(CheckState.Error, $"LS {rated:0.#} A ist größer als für {type} erlaubt ({max:0.#} A laut Kabeltabelle).");
            }
        }

        if (circuit.CableLengthM is null && circuit.Wiring is not { HasLengths: true } && !string.IsNullOrWhiteSpace(circuit.CableType))
        {
            Add(CheckState.Warning, "Kabellänge fehlt.");
        }

        return breaker;
    }

    private static string Name(string name, string fallback) => string.IsNullOrWhiteSpace(name) ? fallback : name;
}
