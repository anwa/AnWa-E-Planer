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
    int Stock)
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

/// <summary>One line of the room list: a part of a combination.</summary>
public sealed record RoomListRow(string Room, string Location, int Combination, string Part, string ArticleNumber, Article? Article);

/// <summary>The material of a project. This class owns the counting; the GUI and the CSV export use it.</summary>
public sealed class MaterialList
{
    private MaterialList(IReadOnlyList<MaterialRow> rows, IReadOnlyList<RoomListRow> roomRows)
    {
        Rows = rows;
        RoomRows = roomRows;
    }

    public IReadOnlyList<MaterialRow> Rows { get; }

    public IReadOnlyList<RoomListRow> RoomRows { get; }

    /// <summary>Sum of the order; articles without price are left out (see <see cref="MissingPrices"/>).</summary>
    public decimal OrderTotal => Rows.Sum(r => r.OrderTotal ?? 0m);

    /// <summary>Articles to order whose price is unknown.</summary>
    public int MissingPrices => Rows.Count(r => r.ToOrder > 0 && r.UnitPrice is null);

    /// <summary>Counts frames, inserts and covers of all combinations of all rooms.</summary>
    public static MaterialList Build(Project project, ICatalogStore catalog)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(catalog);
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var roomRows = new List<RoomListRow>();

        void Add(string? number, string room, string location, int index, string part)
        {
            if (number is null)
            {
                return;
            }

            counts[number] = counts.GetValueOrDefault(number) + 1;
            roomRows.Add(new RoomListRow(room, location, index, part, number, catalog.Find(number)));
        }

        foreach (Room room in project.Rooms)
        {
            for (int c = 0; c < room.Combinations.Count; c++)
            {
                Combination combination = room.Combinations[c];
                Add(combination.FrameArticleNumber, room.Name, combination.Location, c + 1, "Rahmen");
                for (int f = 0; f < combination.Fields.Count; f++)
                {
                    Add(combination.Fields[f].InsertArticleNumber, room.Name, combination.Location, c + 1, $"Feld {f + 1} Gerät");
                    Add(combination.Fields[f].CoverArticleNumber, room.Name, combination.Location, c + 1, $"Feld {f + 1} Abdeckung");
                }
            }
        }

        List<MaterialRow> rows = [.. counts
            .Select(c => new MaterialRow(c.Key, catalog.Find(c.Key), c.Value, catalog.StockOf(c.Key)))
            .OrderBy(r => r.Article?.Kind ?? ArticleKind.Cover)
            .ThenBy(r => r.Article?.Gangs ?? 0)
            .ThenBy(r => r.Type, StringComparer.CurrentCulture)];
        return new MaterialList(rows, roomRows);
    }
}

/// <summary>
/// CSV files for spreadsheets with German settings: semicolon as separator, decimal comma, UTF-8 with byte order mark.
/// </summary>
public static class CsvExport
{
    private static readonly CultureInfo s_german = CultureInfo.GetCultureInfo("de-DE");

    /// <summary>Material list with stock and quantity to order.</summary>
    public static string MaterialList(MaterialList list)
    {
        ArgumentNullException.ThrowIfNull(list);
        var csv = new StringBuilder();
        Line(csv, "Art", "Marke", "Art.-Nr.", "Bez.", "Text", "Menge", "Mein Bestand", "Zu bestellen", "Einzelpreis (€)", "Summe Bestellung (€)", "Preisstand", "Quelle");
        foreach (MaterialRow row in list.Rows)
        {
            Line(csv, row.KindText, row.Brand, row.ArticleNumber, row.Type, row.Name,
                Number(row.Quantity), Number(row.Stock), Number(row.ToOrder),
                Money(row.UnitPrice), Money(row.OrderTotal), row.Article?.PriceDate ?? string.Empty, row.Article?.ProductUrl ?? string.Empty);
        }

        return csv.ToString();
    }

    /// <summary>All parts per room and combination.</summary>
    public static string RoomList(MaterialList list)
    {
        ArgumentNullException.ThrowIfNull(list);
        var csv = new StringBuilder();
        Line(csv, "Raum", "Kombination", "Position", "Teil", "Marke", "Art.-Nr.", "Bez.", "Text");
        foreach (RoomListRow row in list.RoomRows)
        {
            Line(csv, row.Room, Number(row.Combination), row.Location, row.Part, row.Article?.Brand ?? string.Empty,
                row.ArticleNumber, row.Article?.Type ?? string.Empty, row.Article?.Name ?? "nicht im Katalog");
        }

        return csv.ToString();
    }

    /// <summary>Writes the text with byte order mark, so that spreadsheets detect UTF-8.</summary>
    public static void Write(string path, string content) => File.WriteAllText(path, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

    private static string Number(int value) => value.ToString(s_german);

    private static string Money(decimal? value) => value?.ToString("0.00", s_german) ?? string.Empty;

    private static void Line(StringBuilder csv, params string[] values)
        => csv.AppendJoin(';', values.Select(Escape)).Append("\r\n");

    private static string Escape(string value)
        => value.IndexOfAny([';', '"', '\r', '\n']) >= 0 ? "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : value;
}
