using System.Globalization;
using System.Text;

namespace AnWaEPlaner.Core.Planning;

/// <summary>One line of an order: an article and the quantity not covered by the stock.</summary>
public sealed record OrderLine(string ArticleNumber, string Brand, string Type, string Name, int Quantity, decimal? UnitPrice, string? PriceDate, string? ProductUrl, string? Note = null)
{
    public decimal? Total => UnitPrice * Quantity;
}

/// <summary>The order for one supplier.</summary>
public sealed record SupplierOrder(string Supplier, IReadOnlyList<OrderLine> Lines)
{
    /// <summary>Sum of the lines with a known price.</summary>
    public decimal Total => Lines.Sum(l => l.Total ?? 0m);

    /// <summary>Lines without price, which the total does not contain.</summary>
    public int MissingPrices => Lines.Count(l => l.UnitPrice is null);
}

/// <summary>
/// The order list of a project: the articles to order (quantity minus stock) grouped by supplier, and the equipment
/// without article that still has to be procured. AnWa-E-Planer prepares orders; it never sends them.
/// </summary>
public sealed class OrderList
{
    /// <summary>Group name of the articles without supplier.</summary>
    public const string NoSupplier = "Ohne Lieferant";

    private static readonly CultureInfo s_german = CultureInfo.GetCultureInfo("de-DE");

    private OrderList(IReadOnlyList<SupplierOrder> suppliers, IReadOnlyList<EquipmentRow> toProcure, IReadOnlyList<MaterialRow> notInCatalog)
    {
        Suppliers = suppliers;
        ToProcure = toProcure;
        NotInCatalog = notInCatalog;
    }

    public IReadOnlyList<SupplierOrder> Suppliers { get; }

    /// <summary>Equipment without article (boxes, cables, light outlets) that is not part of an order.</summary>
    public IReadOnlyList<EquipmentRow> ToProcure { get; }

    /// <summary>Planned article numbers that are not in the catalog and cannot be ordered.</summary>
    public IReadOnlyList<MaterialRow> NotInCatalog { get; }

    public decimal Total => Suppliers.Sum(s => s.Total);

    public static OrderList Build(MaterialList material)
    {
        ArgumentNullException.ThrowIfNull(material);
        List<SupplierOrder> suppliers = [.. material.Rows
            .Where(r => r.Article is not null && r.ToOrder > 0)
            .GroupBy(r => string.IsNullOrWhiteSpace(r.Article!.Supplier) ? NoSupplier : r.Article.Supplier.Trim(), StringComparer.CurrentCultureIgnoreCase)
            .OrderBy(g => g.Key == NoSupplier ? 1 : 0)
            .ThenBy(g => g.Key, StringComparer.CurrentCulture)
            .Select(g => new SupplierOrder(g.Key, [.. g.Select(r => new OrderLine(r.ArticleNumber, r.Brand, r.Type, r.Name, r.ToOrder, r.UnitPrice, r.Article!.PriceDate, r.Article.ProductUrl, r.Note))]))];
        return new OrderList(suppliers, material.Equipment, [.. material.Rows.Where(r => r.Article is null)]);
    }

    /// <summary>CSV of one supplier's order: semicolon, decimal comma, UTF-8 (written with <see cref="CsvExport.Write"/>).</summary>
    public static string Csv(SupplierOrder order)
    {
        ArgumentNullException.ThrowIfNull(order);
        var csv = new StringBuilder();
        CsvExport.Line(csv, "Art.-Nr.", "Menge", "Marke", "Bez.", "Text", "Einzelpreis (€)", "Summe (€)", "Preisstand", "Produktseite", "Hinweis");
        foreach (OrderLine line in order.Lines)
        {
            CsvExport.Line(csv, line.ArticleNumber, line.Quantity.ToString(s_german), line.Brand, line.Type, line.Name,
                line.UnitPrice?.ToString("0.00", s_german) ?? string.Empty, line.Total?.ToString("0.00", s_german) ?? string.Empty,
                line.PriceDate ?? string.Empty, line.ProductUrl ?? string.Empty, line.Note ?? string.Empty);
        }

        return csv.ToString();
    }

    /// <summary>File name of a supplier's order list, without characters Windows does not allow.</summary>
    public static string FileNameOf(string supplier)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        string clean = new string([.. supplier.Select(c => invalid.Contains(c) ? '_' : c)]).Trim();
        return $"Bestellliste {(clean.Length == 0 ? NoSupplier : clean)}.csv";
    }
}
