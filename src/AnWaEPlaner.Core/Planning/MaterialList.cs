using System.Globalization;
using System.Text;

using AnWaEPlaner.Core.Catalog;
using AnWaEPlaner.Core.Projects;

namespace AnWaEPlaner.Core.Planning;

/// <summary>One article of the material list.</summary>
public sealed record MaterialRow(
    string ArticleNumber,
    Article? Article,
    int Quantity,
    int Stock,
    string? Note = null)
{
    /// <summary>Quantity that is not covered by the stock.</summary>
    public int ToOrder => Math.Max(0, Quantity - Stock);

    public decimal? UnitPrice => Article?.PriceEur;

    /// <summary>Price of the quantity to order; null when the price is unknown.</summary>
    public decimal? OrderTotal => UnitPrice * ToOrder;

    public string KindText => Article?.KindText ?? "unbekannt";

    public string Type => Article?.Type ?? string.Empty;

    public string Name => Article?.Name ?? "nicht im Katalog";

    public string Brand => Article?.Brand ?? string.Empty;
}

/// <summary>Equipment without catalog article, summed over all rooms by kind and description.</summary>
public sealed record EquipmentRow(string KindText, string Description, decimal Quantity, string Unit);

/// <summary>One line of the room list: a part of a combination or an equipment item.</summary>
public sealed record RoomListRow(string Floor, string Room, string Location, int Combination, string Part, string ArticleNumber, Article? Article, string? Text = null, decimal Quantity = 1, string Unit = "Stk.");

/// <summary>The material of a project. This class owns the counting; the GUI and the CSV export use it.</summary>
public sealed class MaterialList
{
    /// <summary>Room name of the distribution board parts in the room list.</summary>
    public const string BoardRoom = "Verteiler";

    /// <summary>Text of the derived device boxes in the equipment rows.</summary>
    public const string DeviceBoxText = "Gerätedose UP (1 je Feld, aus den Kombinationen abgeleitet)";

    private MaterialList(IReadOnlyList<MaterialRow> rows, IReadOnlyList<EquipmentRow> equipment, IReadOnlyList<RoomListRow> roomRows)
    {
        Rows = rows;
        Equipment = equipment;
        RoomRows = roomRows;
    }

    public IReadOnlyList<MaterialRow> Rows { get; }

    /// <summary>Equipment without article: the device boxes of the combinations and the further equipment of the rooms.</summary>
    public IReadOnlyList<EquipmentRow> Equipment { get; }

    public IReadOnlyList<RoomListRow> RoomRows { get; }

    /// <summary>Sum of the order; articles without price are left out (see <see cref="MissingPrices"/>).</summary>
    public decimal OrderTotal => Rows.Sum(r => r.OrderTotal ?? 0m);

    /// <summary>Articles to order whose price is unknown.</summary>
    public int MissingPrices => Rows.Count(r => r.ToOrder > 0 && r.UnitPrice is null);

    /// <summary>Counts frames, inserts and covers of all combinations and the further equipment of all rooms.</summary>
    public static MaterialList Build(Project project, ICatalogStore catalog)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(catalog);
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var equipment = new Dictionary<(EquipmentKind Kind, string Description), decimal>();
        var roomRows = new List<RoomListRow>();
        int deviceBoxes = 0;

        // Rooms in the order of the floors, then in their list order.
        IEnumerable<Room> rooms = project.Rooms.OrderBy(r => FloorIndex(project, r.Floor));
        foreach (Room room in rooms)
        {
            void Add(string? number, string location, int index, string part)
            {
                if (number is null)
                {
                    return;
                }

                counts[number] = counts.GetValueOrDefault(number) + 1;
                roomRows.Add(new RoomListRow(room.Floor, room.Name, location, index, part, number, catalog.Find(number)));
            }

            for (int c = 0; c < room.Combinations.Count; c++)
            {
                Combination combination = room.Combinations[c];
                Add(combination.FrameArticleNumber, combination.Location, c + 1, "Rahmen");
                deviceBoxes += combination.Fields.Count;
                for (int f = 0; f < combination.Fields.Count; f++)
                {
                    Add(combination.Fields[f].InsertArticleNumber, combination.Location, c + 1, $"Feld {f + 1} Gerät");
                    Add(combination.Fields[f].CoverArticleNumber, combination.Location, c + 1, $"Feld {f + 1} Abdeckung");
                }
            }

            foreach (EquipmentItem item in room.Equipment.Where(e => e.Quantity > 0))
            {
                string description = item.Description.Trim();
                equipment[(item.Kind, description)] = equipment.GetValueOrDefault((item.Kind, description)) + item.Quantity;
                roomRows.Add(new RoomListRow(room.Floor, room.Name, string.Empty, 0, EquipmentItem.KindName(item.Kind), string.Empty, null,
                    description, item.Quantity, EquipmentItem.UnitOf(item.Kind)));
            }
        }

        // The distribution board: enclosure, RCDs, MCBs, and the cables of the circuits.
        Board board = project.Board;
        void AddBoard(string? number, string location, string part)
        {
            if (number is null)
            {
                return;
            }

            counts[number] = counts.GetValueOrDefault(number) + 1;
            roomRows.Add(new RoomListRow(string.Empty, BoardRoom, location, 0, part, number, catalog.Find(number)));
        }

        AddBoard(board.EnclosureArticleNumber, string.Empty, "Verteiler");
        foreach (RcdSlot rcd in board.Rcds)
        {
            AddBoard(rcd.ArticleNumber, rcd.Name, "FI-Schutzschalter");
        }

        foreach (Circuit circuit in board.Circuits)
        {
            AddBoard(circuit.BreakerArticleNumber, circuit.Label, "Leitungsschutzschalter");
            foreach ((string cable, decimal length) in circuit.CableRuns())
            {
                equipment[(EquipmentKind.Cable, cable)] = equipment.GetValueOrDefault((EquipmentKind.Cable, cable)) + length;
                roomRows.Add(new RoomListRow(string.Empty, BoardRoom, circuit.Label, 0, EquipmentItem.KindName(EquipmentKind.Cable), string.Empty, null, cable, length, "m"));
            }
        }

        // Boxes and cables with a catalog article are ordered as whole packs or rings; the rest stays without article.
        var notes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        decimal flushBoxes = equipment.Where(e => e.Key.Kind == EquipmentKind.FlushBox).Sum(e => e.Value);
        Article? box = catalog.Find(project.DeviceBoxArticleNumber) is { Kind: ArticleKind.Box } chosen
            ? chosen
            : catalog.Articles.FirstOrDefault(a => a.Kind == ArticleKind.Box);
        if (box is not null && deviceBoxes + flushBoxes > 0)
        {
            decimal needed = deviceBoxes + flushBoxes;
            int packs = Packs(needed, box);
            counts[box.ArticleNumber] = counts.GetValueOrDefault(box.ArticleNumber) + packs;
            notes[box.ArticleNumber] = $"{needed:0.##} Stk. benötigt ({deviceBoxes} Gerätedosen, 1 je Feld, + {flushBoxes:0.##} UP-Dosen)";
            deviceBoxes = 0;
            foreach ((EquipmentKind, string) key in equipment.Keys.Where(k => k.Kind == EquipmentKind.FlushBox).ToList())
            {
                equipment.Remove(key);
            }
        }

        // Junction boxes of the wiring: whole packs of the chosen box, or listed without article.
        int junctionBoxes = board.Circuits.Sum(c => c.Wiring?.JunctionBoxCount ?? 0);
        bool junctionBoxesWithoutArticle = false;
        if (junctionBoxes > 0)
        {
            if (catalog.Find(project.JunctionBoxArticleNumber) is { Kind: ArticleKind.Box } junctionBox)
            {
                counts[junctionBox.ArticleNumber] = counts.GetValueOrDefault(junctionBox.ArticleNumber) + Packs(junctionBoxes, junctionBox);
                string note = $"{junctionBoxes} Abzweigdosen laut Verdrahtung";
                notes[junctionBox.ArticleNumber] = notes.TryGetValue(junctionBox.ArticleNumber, out string? other) ? $"{other}; {note}" : note;
            }
            else
            {
                junctionBoxesWithoutArticle = true;
            }
        }

        foreach (IGrouping<string, KeyValuePair<(EquipmentKind Kind, string Description), decimal>> cable in equipment
                     .Where(e => e.Key.Kind == EquipmentKind.Cable)
                     .GroupBy(e => CableKey(e.Key.Description))
                     .ToList())
        {
            decimal metres = cable.Sum(e => e.Value);
            if (CheapestCable(cable.Key, metres, catalog) is not { } article)
            {
                continue;
            }

            int rings = Packs(metres, article);
            counts[article.ArticleNumber] = counts.GetValueOrDefault(article.ArticleNumber) + rings;
            notes[article.ArticleNumber] = $"{metres:0.##} m benötigt";
            foreach (KeyValuePair<(EquipmentKind, string), decimal> entry in cable)
            {
                equipment.Remove(entry.Key);
            }
        }

        List<EquipmentRow> equipmentRows = [];
        if (deviceBoxes > 0)
        {
            equipmentRows.Add(new EquipmentRow(EquipmentItem.KindName(EquipmentKind.FlushBox), DeviceBoxText, deviceBoxes, "Stk."));
        }

        if (junctionBoxesWithoutArticle)
        {
            equipmentRows.Add(new EquipmentRow(JunctionBoxName, "laut Verdrahtung der Stromkreise", junctionBoxes, "Stk."));
        }

        equipmentRows.AddRange(equipment
            .OrderBy(e => e.Key.Kind)
            .ThenBy(e => e.Key.Description, StringComparer.CurrentCulture)
            .Select(e => new EquipmentRow(EquipmentItem.KindName(e.Key.Kind), e.Key.Description, e.Value, EquipmentItem.UnitOf(e.Key.Kind))));

        List<MaterialRow> rows = [.. counts
            .Select(c => new MaterialRow(c.Key, catalog.Find(c.Key), c.Value, catalog.StockOf(c.Key), notes.GetValueOrDefault(c.Key)))
            .OrderBy(r => r.Article?.Kind ?? ArticleKind.Cover)
            .ThenBy(r => r.Article?.Gangs ?? 0)
            .ThenBy(r => r.Type, StringComparer.CurrentCulture)];
        return new MaterialList(rows, equipmentRows, roomRows);
    }

    /// <summary>Name of the junction boxes of the wiring in the material list.</summary>
    public const string JunctionBoxName = "Abzweigdose";

    /// <summary>Comparable form of a cable type: "NYM-J 3x1,5 mm²" and "NYM-J 3×1,5" are the same.</summary>
    public static string CableKey(string cableType)
        => new string([.. cableType.Replace("mm²", string.Empty, StringComparison.OrdinalIgnoreCase).Replace("mm2", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace('x', '×').Replace('X', '×').Where(c => !char.IsWhiteSpace(c))]).ToUpperInvariant().Replace(",0", string.Empty, StringComparison.Ordinal);

    /// <summary>Whole packs or rings for a needed quantity.</summary>
    public static int Packs(decimal needed, Article article)
    {
        decimal size = article.PackageQuantity is > 0 and { } quantity ? quantity : 1m;
        return (int)Math.Ceiling(needed / size);
    }

    /// <summary>
    /// The cable article of the type that gives the lowest price for the metres (whole rings); articles without price
    /// are used only when no article of the type has a price.
    /// </summary>
    public static Article? CheapestCable(string cableKey, decimal metres, ICatalogStore catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        List<Article> candidates = [.. catalog.Articles.Where(a => a.Kind == ArticleKind.Cable && a.CableType is not null && CableKey(a.CableType) == cableKey)];
        return candidates
            .OrderBy(a => a.PriceEur is null ? 1 : 0)
            .ThenBy(a => a.PriceEur is { } price ? price * Packs(metres, a) : 0m)
            .ThenByDescending(a => a.PackageQuantity ?? 1m)
            .FirstOrDefault();
    }

    private static int FloorIndex(Project project, string floor)
    {
        int index = project.Floors.FindIndex(f => string.Equals(f, floor, StringComparison.CurrentCultureIgnoreCase));
        return index < 0 ? int.MaxValue : index;
    }
}

/// <summary>
/// CSV files for spreadsheets with German settings: semicolon as separator, decimal comma, UTF-8 with byte order mark.
/// </summary>
public static class CsvExport
{
    private static readonly CultureInfo s_german = CultureInfo.GetCultureInfo("de-DE");

    /// <summary>Material list with stock and quantity to order; equipment without article follows without price.</summary>
    public static string MaterialList(MaterialList list)
    {
        ArgumentNullException.ThrowIfNull(list);
        var csv = new StringBuilder();
        Line(csv, "Art", "Marke", "Art.-Nr.", "Bez.", "Text", "Menge", "Einheit", "Mein Bestand", "Zu bestellen", "Einzelpreis (€)", "Summe Bestellung (€)", "Preisstand", "Quelle", "Hinweis");
        foreach (MaterialRow row in list.Rows)
        {
            Line(csv, row.KindText, row.Brand, row.ArticleNumber, row.Type, row.Name,
                Number(row.Quantity), "Stk.", Number(row.Stock), Number(row.ToOrder),
                Money(row.UnitPrice), Money(row.OrderTotal), row.Article?.PriceDate ?? string.Empty, row.Article?.ProductUrl ?? string.Empty, row.Note ?? string.Empty);
        }

        foreach (EquipmentRow row in list.Equipment)
        {
            Line(csv, row.KindText, string.Empty, string.Empty, string.Empty, row.Description,
                Quantity(row.Quantity), row.Unit, string.Empty, Quantity(row.Quantity), string.Empty, string.Empty, string.Empty, string.Empty, string.Empty);
        }

        return csv.ToString();
    }

    /// <summary>All parts per room and combination.</summary>
    public static string RoomList(MaterialList list)
    {
        ArgumentNullException.ThrowIfNull(list);
        var csv = new StringBuilder();
        Line(csv, "Geschoss", "Raum", "Kombination", "Position", "Teil", "Marke", "Art.-Nr.", "Bez.", "Text", "Menge", "Einheit");
        foreach (RoomListRow row in list.RoomRows)
        {
            bool isArticle = row.ArticleNumber.Length > 0;
            Line(csv, row.Floor, row.Room, row.Combination > 0 ? Number(row.Combination) : string.Empty, row.Location, row.Part,
                row.Article?.Brand ?? string.Empty, row.ArticleNumber, row.Article?.Type ?? string.Empty,
                isArticle ? row.Article?.Name ?? "nicht im Katalog" : row.Text ?? string.Empty, Quantity(row.Quantity), row.Unit);
        }

        return csv.ToString();
    }

    /// <summary>Writes the text with byte order mark, so that spreadsheets detect UTF-8.</summary>
    public static void Write(string path, string content) => File.WriteAllText(path, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

    private static string Number(int value) => value.ToString(s_german);

    private static string Quantity(decimal value) => value.ToString("0.##", s_german);

    private static string Money(decimal? value) => value?.ToString("0.00", s_german) ?? string.Empty;

    /// <summary>Appends one CSV line with the values escaped.</summary>
    internal static void Line(StringBuilder csv, params string[] values)
        => csv.AppendJoin(';', values.Select(Escape)).Append("\r\n");

    private static string Escape(string value)
        => value.IndexOfAny([';', '"', '\r', '\n']) >= 0 ? "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : value;
}
