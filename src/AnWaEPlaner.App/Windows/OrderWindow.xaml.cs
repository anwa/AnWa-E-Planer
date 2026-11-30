using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;

using AnWaEPlaner.Core.Planning;
using AnWaEPlaner.Core.Projects;
using AnWaEPlaner.Services;

using AnWaSoft.Design.Wpf.Controls;
using AnWaSoft.Design.Wpf.Status;

using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace AnWaEPlaner.Windows;

/// <summary>The order list per supplier, with CSV export and printing; orders are never sent by the application.</summary>
public partial class OrderWindow : ChromeWindow
{
    private static readonly CultureInfo s_german = CultureInfo.GetCultureInfo("de-DE");

    private readonly Project _project;
    private readonly OrderList _orders;
    private readonly ILogger _logger;

    public OrderWindow(Project project, OrderList orders, ILogger logger)
    {
        _project = project;
        _orders = orders;
        _logger = logger;
        InitializeComponent();
        Title = $"Bestellliste – {project.Name}";

        SupplierList.ItemsSource = orders.Suppliers.Select(s => new
        {
            Title = $"{s.Supplier.ToUpper(s_german)} · {s.Lines.Count} ARTIKEL",
            TotalText = s.MissingPrices > 0 ? $"{s.Total.ToString("C", s_german)} ({s.MissingPrices} ohne Preis)" : s.Total.ToString("C", s_german),
            s.Lines,
        }).ToList();
        TotalText.Text = orders.Suppliers.Count == 0 ? "Nichts zu bestellen" : $"Bestellwert {orders.Total.ToString("C", s_german)}";
        EmptyText.Visibility = orders.Suppliers.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        ProcureGrid.ItemsSource = orders.ToProcure;
        ProcurePanel.Visibility = orders.ToProcure.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (orders.NotInCatalog.Count > 0)
        {
            MissingText.Text = "Nicht im Katalog und daher nicht in der Bestellliste: " + string.Join(", ", orders.NotInCatalog.Select(r => $"{r.ArticleNumber} ({r.Quantity}×)"));
            MissingBanner.Visibility = Visibility.Visible;
        }
    }

    private void OnLineDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if ((sender as DataGrid)?.SelectedItem is not OrderLine { ProductUrl: { } url }
            || !Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            _logger.LogWarning(ex, "The product page {Url} could not be opened.", url);
        }
    }

    private void OnCsvClick(object sender, RoutedEventArgs e)
    {
        if (_orders.Suppliers.Count == 0)
        {
            MessageDialog.Show(this, "Es ist nichts zu bestellen.", Title, StatusKind.Neutral);
            return;
        }

        var dialog = new OpenFolderDialog { Title = "Ordner für die Bestelllisten" };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        List<string> files = [.. _orders.Suppliers.Select(s => Path.Combine(dialog.FolderName, OrderList.FileNameOf(s.Supplier)))];
        if (files.Any(File.Exists)
            && !MessageDialog.Confirm(this, "Einige Bestelllisten gibt es in diesem Ordner schon. Ersetzen?", Title, "Ersetzen", "Abbrechen", StatusKind.Warning))
        {
            return;
        }

        try
        {
            for (int i = 0; i < files.Count; i++)
            {
                CsvExport.Write(files[i], OrderList.Csv(_orders.Suppliers[i]));
            }

            MessageDialog.Show(this, "Exportiert:\n" + string.Join("\n", files), Title, StatusKind.Ok);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "The order list export to {Folder} failed.", dialog.FolderName);
            MessageDialog.Show(this, $"Der Export ist fehlgeschlagen:\n{ex.Message}", Title, StatusKind.Error);
        }
    }

    private void OnPrintClick(object sender, RoutedEventArgs e)
    {
        var dialog = new PrintDialog();
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        FlowDocument document = OrderDocument.Create(_project, _orders, DateTime.Now);
        document.PageWidth = dialog.PrintableAreaWidth;
        document.PageHeight = dialog.PrintableAreaHeight;
        document.ColumnWidth = dialog.PrintableAreaWidth;
        dialog.PrintDocument(((IDocumentPaginatorSource)document).DocumentPaginator, Title);
    }
}
