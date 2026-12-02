using System.Printing;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

using AnWaEPlaner.Core.Planning;
using AnWaEPlaner.Core.Services;
using AnWaEPlaner.Services;
using AnWaEPlaner.ViewModels;

using AnWaSoft.Design.Wpf.Controls;
using AnWaSoft.Design.Wpf.Status;

using Microsoft.Win32;

namespace AnWaEPlaner.Windows;

/// <summary>The single-line diagram of every circuit, shown, printed or saved as SVG.</summary>
public partial class CircuitDiagramWindow : ChromeWindow
{
    private const double PageMargin = 48;

    private readonly BoardViewModel _board;

    public CircuitDiagramWindow(BoardViewModel board, ISettingsService settings, CircuitViewModel? selected)
    {
        _board = board;
        InitializeComponent();
        PaneLayout.Attach(this, settings, "Diagram", ListColumn, SheetColumn);
        CircuitList.ItemsSource = board.Circuits;
        CircuitList.SelectedItem = selected ?? board.Circuits.FirstOrDefault();
        CircuitList.ScrollIntoView(CircuitList.SelectedItem);
    }

    private CircuitViewModel? Current => CircuitList.SelectedItem as CircuitViewModel;

    private DiagramDrawing DrawingOf(CircuitViewModel circuit) => DiagramDrawing.Of(_board.DiagramOf(circuit.Model), DateTime.Now);

    private void OnCircuitSelected(object sender, SelectionChangedEventArgs e)
    {
        Sheet.Drawing = Current is { } circuit ? DrawingOf(circuit) : null;
        SheetScroll.ScrollToTop();
    }

    private void OnSvgClick(object sender, RoutedEventArgs e)
    {
        if (Current is not { } circuit)
        {
            MessageDialog.Show(this, "Es gibt noch keinen Stromkreis.", Title, StatusKind.Neutral);
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Übersichtsschaltplan speichern",
            Filter = "SVG-Grafik (*.svg)|*.svg",
            FileName = FileName($"Übersichtsschaltplan {circuit.Model.Label}") + ".svg",
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            File.WriteAllText(dialog.FileName, DrawingOf(circuit).ToSvg(), new UTF8Encoding(false));
            MessageDialog.Show(this, $"Gespeichert:\n{dialog.FileName}", Title, StatusKind.Ok);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageDialog.Show(this, $"Das Speichern ist fehlgeschlagen:\n{ex.Message}", Title, StatusKind.Error);
        }
    }

    private void OnPrintClick(object sender, RoutedEventArgs e)
    {
        List<CircuitViewModel> circuits = PrintAll.IsChecked == true ? [.. _board.Circuits] : Current is { } current ? [current] : [];
        if (circuits.Count == 0)
        {
            MessageDialog.Show(this, "Es gibt noch keinen Stromkreis.", Title, StatusKind.Neutral);
            return;
        }

        var dialog = new PrintDialog();
        dialog.PrintTicket.PageOrientation = PageOrientation.Landscape;
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        double width = dialog.PrintableAreaWidth;
        double height = dialog.PrintableAreaHeight;
        var document = new FixedDocument();
        document.DocumentPaginator.PageSize = new Size(width, height);
        foreach (CircuitViewModel circuit in circuits)
        {
            var page = new FixedPage { Width = width, Height = height };
            var sheet = new Viewbox
            {
                Width = width - (2 * PageMargin),
                Height = height - (2 * PageMargin),
                Stretch = System.Windows.Media.Stretch.Uniform,
                VerticalAlignment = VerticalAlignment.Top,
                Child = new DiagramView { Drawing = DrawingOf(circuit) },
            };
            FixedPage.SetLeft(sheet, PageMargin);
            FixedPage.SetTop(sheet, PageMargin);
            page.Children.Add(sheet);
            page.Measure(new Size(width, height));
            page.Arrange(new Rect(0, 0, width, height));
            document.Pages.Add(new PageContent { Child = page });
        }

        dialog.PrintDocument(document.DocumentPaginator, circuits.Count == 1 ? $"Übersichtsschaltplan {circuits[0].Model.Label}" : "Übersichtsschaltpläne");
    }

    private static string FileName(string text)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        return new string([.. text.Select(c => invalid.Contains(c) ? '_' : c)]).Trim();
    }
}
