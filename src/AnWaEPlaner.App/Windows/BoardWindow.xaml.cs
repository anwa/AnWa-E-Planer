using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;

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
    private readonly ISettingsService _settings;
    private bool _arrangePending;

    public BoardWindow(BoardViewModel board, ICableTableStore cables, ISettingsService settings)
    {
        _board = board;
        _cables = cables;
        _settings = settings;
        InitializeComponent();
        DataContext = board;
        PaneLayout.Attach(this, settings, "Board", RcdColumn, CircuitColumn);

        // The circuits are shown in groups by RCD; the order within the groups is the order of the list.
        CollectionViewSource.GetDefaultView(board.Circuits).GroupDescriptions.Add(new PropertyGroupDescription(nameof(CircuitViewModel.Group)));
        board.ArrangeRequested += OnArrangeRequested;
        Closed += (_, _) => board.ArrangeRequested -= OnArrangeRequested;
    }

    /// <summary>
    /// Sorts and regroups the circuits after the current edit: a cell that is still being edited is committed first,
    /// because the list cannot be regrouped during an edit.
    /// </summary>
    private void OnArrangeRequested(object? sender, EventArgs e)
    {
        if (_arrangePending)
        {
            return;
        }

        _arrangePending = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
        {
            _arrangePending = false;
            CircuitGrid.CommitEdit(DataGridEditingUnit.Row, true);
            ICollectionView view = CollectionViewSource.GetDefaultView(_board.Circuits);
            if (view is IEditableCollectionView { IsEditingItem: true } or IEditableCollectionView { IsAddingNew: true })
            {
                return;
            }

            _board.Arrange();
            view.Refresh();
        });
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

    private void OnDiagramClick(object sender, RoutedEventArgs e)
    {
        CircuitGrid.CommitEdit(DataGridEditingUnit.Row, true);
        new CircuitDiagramWindow(_board, _settings, CircuitGrid.SelectedItem as CircuitViewModel) { Owner = this }.ShowDialog();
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
