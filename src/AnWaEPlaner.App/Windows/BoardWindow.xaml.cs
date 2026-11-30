using System.Windows;

using AnWaEPlaner.Core.Planning;
using AnWaEPlaner.Core.Services;
using AnWaEPlaner.Services;
using AnWaEPlaner.ViewModels;

using AnWaSoft.Design.Wpf.Controls;
using AnWaSoft.Design.Wpf.Status;

namespace AnWaEPlaner.Windows;

/// <summary>The distribution board: enclosure, RCDs, circuits with MCB, cable and length.</summary>
public partial class BoardWindow : ChromeWindow
{
    private readonly BoardViewModel _board;
    private readonly ICableTableStore _cables;

    public BoardWindow(BoardViewModel board, ICableTableStore cables, ISettingsService settings)
    {
        _board = board;
        _cables = cables;
        InitializeComponent();
        DataContext = board;
        PaneLayout.Attach(this, settings, "Board", RcdColumn, CircuitColumn);
    }

    private void OnAddRcdClick(object sender, RoutedEventArgs e) => _board.AddRcd();

    private void OnRemoveRcdClick(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is RcdViewModel rcd
            && MessageDialog.Confirm(this, $"„{rcd.Name}“ löschen? Die Stromkreise dahinter sind danach keinem FI zugeordnet.", "FI löschen", "Löschen", "Abbrechen", StatusKind.Warning))
        {
            _board.RemoveRcd(rcd);
        }
    }

    private void OnAddCircuitClick(object sender, RoutedEventArgs e) => _board.AddCircuit();

    private void OnRemoveCircuitClick(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is CircuitViewModel circuit
            && MessageDialog.Confirm(this, $"„{circuit.Name}“ löschen? Geräte und Ausstattung dieses Stromkreises sind danach keinem Stromkreis zugeordnet.",
                "Stromkreis löschen", "Löschen", "Abbrechen", StatusKind.Warning))
        {
            _board.RemoveCircuit(circuit);
        }
    }

    private void OnCableTableClick(object sender, RoutedEventArgs e)
    {
        var window = new CableTableWindow(_cables) { Owner = this };
        if (window.ShowDialog() == true)
        {
            _board.Reload();
            _board.Update();
        }
    }
}
