using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

using AnWaEPlaner.Core.Planning;
using AnWaEPlaner.Core.Projects;

namespace AnWaEPlaner.Services;

/// <summary>
/// The printable order list: a flow document in black on white, independent of the window theme. Printed with the
/// Windows print dialog, which also saves it as PDF ("Microsoft Print to PDF").
/// </summary>
public static class OrderDocument
{
    private static readonly CultureInfo s_german = CultureInfo.GetCultureInfo("de-DE");

    public static FlowDocument Create(Project project, OrderList orders, DateTime created)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(orders);
        var document = new FlowDocument
        {
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 11,
            Foreground = Brushes.Black,
            Background = Brushes.White,
            PagePadding = new Thickness(56, 48, 56, 48),
        };

        document.Blocks.Add(new Paragraph(new Run($"Bestellliste – {project.Name}")) { FontSize = 20, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
        string subtitle = string.Join(" · ", new[] { project.Address, $"erstellt am {created.ToString("dd.MM.yyyy HH:mm", s_german)}" }.Where(s => !string.IsNullOrWhiteSpace(s)));
        document.Blocks.Add(new Paragraph(new Run(subtitle)) { Foreground = Brushes.DimGray, Margin = new Thickness(0, 0, 0, 12) });
        document.Blocks.Add(new Paragraph(new Run(
            "Mengen abzüglich „Mein Bestand“. Preise brutto mit dem angegebenen Preisstand; der aktuelle Preis steht beim Lieferanten. "
            + "AnWa-E-Planer sendet keine Bestellungen und ist eine Planungshilfe; sie ersetzt nicht die Planung, Installation und Abnahme durch eine Elektrofachkraft."))
        { Foreground = Brushes.DimGray, FontSize = 9.5, Margin = new Thickness(0, 0, 0, 16) });

        if (orders.Suppliers.Count == 0)
        {
            document.Blocks.Add(new Paragraph(new Run("Es ist nichts zu bestellen.")));
        }

        foreach (SupplierOrder supplier in orders.Suppliers)
        {
            document.Blocks.Add(Heading(supplier.Supplier));
            Table table = NewTable([90, 40, 90, 0, 60, 66]);
            AddRow(table, true, "Art.-Nr.", "Menge", "Bez.", "Text", "Einzelpreis", "Summe");
            foreach (OrderLine line in supplier.Lines)
            {
                AddRow(table, false, line.ArticleNumber, line.Quantity.ToString(s_german), line.Type, line.Note is null ? line.Name : $"{line.Name} ({line.Note})", Money(line.UnitPrice), Money(line.Total));
            }

            AddRow(table, true, string.Empty, string.Empty, string.Empty, supplier.MissingPrices > 0 ? $"Summe ({supplier.MissingPrices} ohne Preis)" : "Summe", string.Empty, Money(supplier.Total));
            document.Blocks.Add(table);
        }

        if (orders.Suppliers.Count > 1)
        {
            document.Blocks.Add(new Paragraph(new Run($"Gesamt: {Money(orders.Total)}")) { FontWeight = FontWeights.SemiBold, TextAlignment = TextAlignment.Right });
        }

        if (orders.ToProcure.Count > 0)
        {
            document.Blocks.Add(Heading("Noch zu beschaffen (ohne Artikel)"));
            Table table = NewTable([120, 0, 60, 40]);
            AddRow(table, true, "Art", "Beschreibung", "Menge", "Einheit");
            foreach (EquipmentRow row in orders.ToProcure)
            {
                AddRow(table, false, row.KindText, row.Description, row.Quantity.ToString("0.##", s_german), row.Unit);
            }

            document.Blocks.Add(table);
        }

        if (orders.NotInCatalog.Count > 0)
        {
            document.Blocks.Add(Heading("Nicht im Katalog"));
            document.Blocks.Add(new Paragraph(new Run(string.Join(", ", orders.NotInCatalog.Select(r => $"{r.ArticleNumber} ({r.Quantity}×)")))));
        }

        return document;
    }

    private static Paragraph Heading(string text) => new(new Run(text)) { FontSize = 14, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 14, 0, 6) };

    // Width 0 is the column that takes the remaining space.
    private static Table NewTable(int[] widths)
    {
        var table = new Table { CellSpacing = 0, Margin = new Thickness(0, 0, 0, 8) };
        foreach (int width in widths)
        {
            table.Columns.Add(new TableColumn { Width = width == 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(width) });
        }

        table.RowGroups.Add(new TableRowGroup());
        return table;
    }

    private static void AddRow(Table table, bool bold, params string[] values)
    {
        var row = new TableRow();
        for (int i = 0; i < values.Length; i++)
        {
            bool number = values.Length > 4 ? i is 1 or 4 or 5 : i == 2;
            row.Cells.Add(new TableCell(new Paragraph(new Run(values[i])) { Margin = new Thickness(0), TextAlignment = number ? TextAlignment.Right : TextAlignment.Left })
            {
                Padding = new Thickness(4, 3, 4, 3),
                BorderBrush = Brushes.LightGray,
                BorderThickness = new Thickness(0, 0, 0, 0.5),
                FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
            });
        }

        table.RowGroups[0].Rows.Add(row);
    }

    private static string Money(decimal? value) => value?.ToString("C", s_german) ?? "–";
}
