using System.Globalization;
using System.Text.RegularExpressions;

using AnWaEPlaner.Core.Catalog;
using AnWaEPlaner.Core.Projects;

namespace AnWaEPlaner.Core.Planning;

/// <summary>Symbol of a consumer in the single-line diagram.</summary>
public enum DiagramSymbol
{
    Light,
    Switch,
    Socket,
    Data,
    Tv,
    Telephone,
    Other,
}

/// <summary>Equal devices of a room on the circuit, for example "3× Steckdose 20 EUC-914".</summary>
public sealed record DiagramItem(DiagramSymbol Symbol, string Label, string? Detail, decimal Count);

/// <summary>A room with the devices of the circuit in it; the diagram shows it as one junction box.</summary>
public sealed record DiagramRoom(string Floor, string Name, IReadOnlyList<DiagramItem> Items);

/// <summary>
/// The content of the single-line diagram (Übersichtsschaltplan) of one circuit: its RCD, its MCB, its cable and the
/// devices assigned to it, grouped by room. The wiring is not known to the project, so the diagram is schematic: one
/// junction box per room, the devices of the room behind it.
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
            var items = new List<DiagramItem>();
            foreach (Field field in room.Combinations.SelectMany(c => c.Fields).Where(f => f.CircuitId == circuit.Id))
            {
                Article? insert = catalog.Find(field.InsertArticleNumber);
                (DiagramSymbol symbol, string label) = insert?.Function switch
                {
                    DeviceFunction.Socket => (DiagramSymbol.Socket, insert.Outlets is > 1 and { } outlets ? $"Steckdose {outlets}-fach" : "Steckdose"),
                    DeviceFunction.Switch => (DiagramSymbol.Switch, "Schalter"),
                    DeviceFunction.Data => (DiagramSymbol.Data, "Datendose"),
                    _ => (DiagramSymbol.Other, insert is null ? "Gerät ohne Einsatz" : "Gerät"),
                };
                Add(items, symbol, label, insert?.Type, 1);
            }

            foreach (EquipmentItem item in room.Equipment.Where(e => e.CircuitId == circuit.Id))
            {
                DiagramSymbol? symbol = item.Kind switch
                {
                    EquipmentKind.LightOutlet => DiagramSymbol.Light,
                    EquipmentKind.Network => DiagramSymbol.Data,
                    EquipmentKind.Tv => DiagramSymbol.Tv,
                    EquipmentKind.Telephone => DiagramSymbol.Telephone,
                    EquipmentKind.Other => DiagramSymbol.Other,
                    _ => null, // boxes and cables are no consumers
                };
                if (symbol is { } s)
                {
                    Add(items, s, EquipmentItem.KindName(item.Kind), string.IsNullOrWhiteSpace(item.Description) ? null : item.Description.Trim(), item.Quantity);
                }
            }

            if (items.Count > 0)
            {
                rooms.Add(new DiagramRoom(room.Floor, string.IsNullOrWhiteSpace(room.Name) ? "Raum" : room.Name, items));
            }
        }

        return new CircuitDiagram(
            project.Name,
            circuit.Label,
            rcd is null ? null : Designation.Label(rcd.Name, null, "FI"),
            rcdArticle is null ? null : RcdDescription(rcdArticle),
            Designation.Label(circuit.Designation, null, "LS"),
            breaker is null ? null : BreakerDescription(breaker),
            string.IsNullOrWhiteSpace(circuit.CableType) ? null : circuit.CableType.Trim(),
            ConductorsOf(circuit.CableType),
            circuit.CableLengthM,
            rooms);
    }

    /// <summary>Number of conductors of a cable type such as "NYM-J 3×1,5"; null when the type does not name it.</summary>
    public static int? ConductorsOf(string? cableType)
        => cableType is not null && ConductorPattern().Match(cableType) is { Success: true } match ? int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) : null;

    private static void Add(List<DiagramItem> items, DiagramSymbol symbol, string label, string? detail, decimal count)
    {
        int index = items.FindIndex(i => i.Symbol == symbol && i.Label == label && i.Detail == detail);
        if (index < 0)
        {
            items.Add(new DiagramItem(symbol, label, detail, count));
        }
        else
        {
            items[index] = items[index] with { Count = items[index].Count + count };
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
