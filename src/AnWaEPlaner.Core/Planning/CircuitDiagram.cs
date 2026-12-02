using System.Globalization;
using System.Text.RegularExpressions;

using AnWaEPlaner.Core.Catalog;
using AnWaEPlaner.Core.Projects;

namespace AnWaEPlaner.Core.Planning;

/// <summary>Graphical symbol of a device in the diagram, after the symbols of installation plans.</summary>
public enum DiagramSymbol
{
    /// <summary>Socket outlet with protective contact.</summary>
    Socket,

    /// <summary>Light outlet (Leuchte).</summary>
    Light,

    SwitchOff,
    SwitchTwoWay,
    SwitchDoubleTwoWay,
    SwitchIntermediate,
    SwitchSeries,
    Pushbutton,
    Dimmer,

    /// <summary>Data outlet (Datensteckdose).</summary>
    Data,

    /// <summary>Antenna outlet (TV/SAT).</summary>
    Antenna,

    /// <summary>Telephone outlet.</summary>
    Telephone,

    /// <summary>Electrical appliance in general.</summary>
    Appliance,
}

/// <summary>One symbol of a point; <see cref="Multiple"/> above 1 is drawn with a stroke and the number (/2, /4).</summary>
public sealed record DiagramSymbolSpec(DiagramSymbol Symbol, int Multiple = 1);

/// <summary>
/// One installation point of a room on the circuit: a switch combination with the symbols of its fields that belong to
/// the circuit, or a further equipment item such as a light outlet.
/// </summary>
/// <param name="Key">The key the wiring refers to (<see cref="PointKey"/>).</param>
/// <param name="Room">The room of the point.</param>
/// <param name="Symbols">The symbols, side by side.</param>
/// <param name="Label">Position or description.</param>
/// <param name="Detail">Types or kind.</param>
/// <param name="UniversalSwitches">The fields with a universal switch insert, whose use the user can set.</param>
public sealed record DiagramPoint(
    string Key,
    string Room,
    IReadOnlyList<DiagramSymbolSpec> Symbols,
    string Label,
    string? Detail,
    IReadOnlyList<Field>? UniversalSwitches = null);

/// <summary>A room with the points of the circuit in it; the diagram shows it as one junction box.</summary>
public sealed record DiagramRoom(string Floor, string Name, IReadOnlyList<DiagramPoint> Points);

/// <summary>
/// The content of the single-line diagram (Übersichtsschaltplan) of one circuit: its RCD, its MCB, its cable and the
/// devices assigned to it, grouped by room as installation points: one per switch combination, one per further
/// equipment item. The wiring is not known to the project, so the diagram is schematic: one junction box per room, the
/// points of the room behind it.
/// </summary>
public sealed partial record CircuitDiagram(
    string ProjectName,
    string CircuitLabel,
    string? RcdDesignation,
    string? RcdText,
    string McbDesignation,
    string? McbText,
    string? CableType,
    int? Conductors,
    decimal? CableLengthM,
    IReadOnlyList<DiagramRoom> Rooms)
{
    /// <summary>The wiring the user planned, completed with the points it does not hold yet; null for the automatic layout.</summary>
    public CircuitWiring? Wiring { get; init; }

    public IEnumerable<DiagramPoint> Points => Rooms.SelectMany(r => r.Points);

    private static readonly CultureInfo s_german = CultureInfo.GetCultureInfo("de-DE");

    /// <summary>Collects the diagram of <paramref name="circuit"/> from the project and the catalog.</summary>
    public static CircuitDiagram Build(Project project, ICatalogStore catalog, Circuit circuit)
    {
        RcdSlot? rcd = project.Board.Rcds.FirstOrDefault(r => r.Id == circuit.RcdId);
        Article? rcdArticle = catalog.Find(rcd?.ArticleNumber);
        Article? breaker = catalog.Find(circuit.BreakerArticleNumber);

        var rooms = new List<DiagramRoom>();
        IEnumerable<Room> ordered = project.Rooms
            .Select((room, index) => (room, index))
            .OrderBy(r => FloorIndex(project, r.room.Floor))
            .ThenBy(r => r.index)
            .Select(r => r.room);
        foreach (Room room in ordered)
        {
            var points = new List<DiagramPoint>();
            foreach (Combination combination in room.Combinations)
            {
                if (PointOf(combination, room, circuit, catalog) is { } point)
                {
                    points.Add(point);
                }
            }

            foreach (EquipmentItem item in room.Equipment.Where(e => e.CircuitId == circuit.Id))
            {
                points.AddRange(PointsOf(item, room));
            }

            if (points.Count > 0)
            {
                rooms.Add(new DiagramRoom(room.Floor, string.IsNullOrWhiteSpace(room.Name) ? "Raum" : room.Name, points));
            }
        }

        var diagram = new CircuitDiagram(
            project.Name,
            circuit.Label,
            rcd is null ? null : Designation.Label(rcd.Name, null, "FI"),
            rcdArticle is null ? null : RcdDescription(rcdArticle),
            Designation.Label(circuit.Designation, null, "LS"),
            breaker is null ? null : BreakerDescription(breaker),
            string.IsNullOrWhiteSpace(circuit.CableType) ? null : circuit.CableType.Trim(),
            ConductorsOf(circuit.CableType),
            circuit.WiringLengthM ?? circuit.CableLengthM,
            rooms);
        return circuit.Wiring is null ? diagram : diagram with { Wiring = WiringLayout.Sync(circuit.Wiring, diagram) };
    }

    /// <summary>Number of conductors of a cable type such as "NYM-J 3×1,5"; null when the type does not name it.</summary>
    public static int? ConductorsOf(string? cableType)
        => cableType is not null && ConductorPattern().Match(cableType) is { Success: true } match ? int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) : null;

    /// <summary>Largest number of equal equipment items that are drawn one by one; more are one symbol with a count.</summary>
    public const int MaxSeparateItems = 8;

    /// <summary>The symbol of a switch insert, from the kind its manufacturer names; a switch of unknown kind is drawn as off switch.</summary>
    public static DiagramSymbol SymbolOf(SwitchKind? kind, SwitchKind? use = null) => (kind == SwitchKind.OffOrTwoWay && use is SwitchKind.TwoWay ? SwitchKind.TwoWay : kind) switch
    {
        SwitchKind.TwoWay => DiagramSymbol.SwitchTwoWay,
        SwitchKind.DoubleTwoWay => DiagramSymbol.SwitchDoubleTwoWay,
        SwitchKind.Intermediate => DiagramSymbol.SwitchIntermediate,
        SwitchKind.Series => DiagramSymbol.SwitchSeries,
        SwitchKind.Pushbutton => DiagramSymbol.Pushbutton,
        SwitchKind.Dimmer => DiagramSymbol.Dimmer,
        _ => DiagramSymbol.SwitchOff,
    };

    /// <summary>
    /// The point of a combination with the fields that belong to the circuit, in the order of the fields; the sockets of a
    /// frame are one socket symbol with their number (/2, /4), as are the data outlets; switches stay one symbol each.
    /// </summary>
    private static DiagramPoint? PointOf(Combination combination, Room room, Circuit circuit, ICatalogStore catalog)
    {
        List<Field> fields = [.. combination.Fields.Where(f => f.CircuitId == circuit.Id)];
        if (fields.Count == 0)
        {
            return null;
        }

        var symbols = new List<DiagramSymbolSpec>();
        var types = new List<(string Type, int Count)>();
        foreach (Field field in fields)
        {
            Article? insert = catalog.Find(field.InsertArticleNumber);
            string type = insert is null ? "ohne Einsatz" : string.IsNullOrWhiteSpace(insert.Type) ? insert.Name : insert.Type;
            int typeIndex = types.FindIndex(t => t.Type == type);
            if (typeIndex < 0)
            {
                types.Add((type, 1));
            }
            else
            {
                types[typeIndex] = (type, types[typeIndex].Count + 1);
            }

            int outlets = Math.Max(insert?.Outlets ?? 1, 1);
            switch (insert?.Function)
            {
                case DeviceFunction.Socket:
                    Merge(symbols, DiagramSymbol.Socket, outlets);
                    break;
                case DeviceFunction.Data:
                    Merge(symbols, DiagramSymbol.Data, outlets);
                    break;
                case DeviceFunction.Switch:
                    symbols.Add(new DiagramSymbolSpec(SymbolOf(insert.SwitchKind, field.SwitchUse)));
                    break;
                default:
                    symbols.Add(new DiagramSymbolSpec(DiagramSymbol.Appliance));
                    break;
            }
        }

        string detail = string.Join(" + ", types.Select(t => t.Count == 1 ? t.Type : $"{t.Count}× {t.Type}"));
        List<Field> universal = [.. fields.Where(f => catalog.Find(f.InsertArticleNumber)?.SwitchKind == SwitchKind.OffOrTwoWay)];
        return new DiagramPoint(
            PointKey.Of(combination),
            room.Name,
            symbols,
            string.IsNullOrWhiteSpace(combination.Location) ? "Kombination" : combination.Location.Trim(),
            detail,
            universal);
    }

    private static void Merge(List<DiagramSymbolSpec> symbols, DiagramSymbol symbol, int count)
    {
        int index = symbols.FindIndex(s => s.Symbol == symbol);
        if (index < 0)
        {
            symbols.Add(new DiagramSymbolSpec(symbol, count));
        }
        else
        {
            symbols[index] = symbols[index] with { Multiple = symbols[index].Multiple + count };
        }
    }

    /// <summary>The points of an equipment item: one per piece, or one with the count when there are many or the quantity is not whole.</summary>
    private static IEnumerable<DiagramPoint> PointsOf(EquipmentItem item, Room room)
    {
        DiagramSymbol? symbol = item.Kind switch
        {
            EquipmentKind.LightOutlet => DiagramSymbol.Light,
            EquipmentKind.Network => DiagramSymbol.Data,
            EquipmentKind.Tv => DiagramSymbol.Antenna,
            EquipmentKind.Telephone => DiagramSymbol.Telephone,
            EquipmentKind.Other => DiagramSymbol.Appliance,
            _ => null, // boxes and cables are no consumers
        };
        if (symbol is not { } s || item.Quantity <= 0)
        {
            yield break;
        }

        string label = string.IsNullOrWhiteSpace(item.Description) ? EquipmentItem.KindName(item.Kind) : item.Description.Trim();
        string? detail = string.IsNullOrWhiteSpace(item.Description) ? null : EquipmentItem.KindName(item.Kind);
        if (item.Quantity == decimal.Truncate(item.Quantity) && item.Quantity <= MaxSeparateItems)
        {
            for (int i = 0; i < (int)item.Quantity; i++)
            {
                yield return new DiagramPoint(PointKey.Of(item, i), room.Name, [new DiagramSymbolSpec(s)], label, detail);
            }
        }
        else
        {
            yield return new DiagramPoint(PointKey.Of(item, 0), room.Name, [new DiagramSymbolSpec(s)], $"{item.Quantity.ToString("0.##", s_german)}× {label}", detail);
        }
    }

    private static int FloorIndex(Project project, string floor)
    {
        int index = project.Floors.FindIndex(f => string.Equals(f, floor, StringComparison.CurrentCultureIgnoreCase));
        return index < 0 ? int.MaxValue : index;
    }

    private static string RcdDescription(Article article)
    {
        var parts = new List<string> { $"{article.Brand} {article.Type}".Trim() };
        if (article.RatedCurrentA is { } rated)
        {
            parts.Add($"{rated.ToString("0.#", s_german)} A");
        }

        if (article.Poles is { } poles)
        {
            parts.Add($"{poles}-polig");
        }

        if (article.ResidualCurrentMa is { } residual)
        {
            parts.Add(article.RcdType is { Length: > 0 } type ? $"{residual} mA Typ {type}" : $"{residual} mA");
        }

        return string.Join(" · ", parts);
    }

    private static string BreakerDescription(Article article)
    {
        var parts = new List<string>();
        if (article.RatedCurrentA is { } rated)
        {
            parts.Add($"{article.Characteristic}{rated.ToString("0.#", s_german)}");
        }

        if (article.Poles is { } poles)
        {
            parts.Add($"{poles}-polig");
        }

        parts.Add($"{article.Brand} {article.Type}".Trim());
        return string.Join(" · ", parts);
    }

    [GeneratedRegex(@"(\d+)\s*[×xX]\s*\d")]
    private static partial Regex ConductorPattern();
}
