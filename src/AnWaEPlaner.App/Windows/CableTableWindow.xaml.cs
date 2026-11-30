using System.Collections.ObjectModel;
using System.Windows;

using AnWaEPlaner.Core.Planning;

using AnWaSoft.Design.Wpf.Controls;
using AnWaSoft.Design.Wpf.Status;

namespace AnWaEPlaner.Windows;

/// <summary>Edits the cable table; the user enters and confirms the highest MCB rating per cable type.</summary>
public partial class CableTableWindow : ChromeWindow
{
    private readonly ICableTableStore _store;
    private readonly ObservableCollection<CableRow> _rows;

    public CableTableWindow(ICableTableStore store)
    {
        _store = store;
        InitializeComponent();
        _rows = [.. store.Table.Rows.Select(r => new CableRow { CableType = r.CableType, MaxBreakerA = r.MaxBreakerA })];
        RowGrid.ItemsSource = _rows;
        SourceBox.Text = store.Table.Source ?? string.Empty;
        ConfirmedBox.IsChecked = store.Table.Confirmed;
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        RowGrid.CommitEdit();
        RowGrid.CommitEdit();
        if (System.Windows.Controls.Validation.GetHasError(RowGrid))
        {
            MessageDialog.Show(this, "Eine Zelle enthält keine gültige Zahl.", Title, StatusKind.Warning);
            return;
        }

        var table = new CableTable
        {
            Source = string.IsNullOrWhiteSpace(SourceBox.Text) ? null : SourceBox.Text.Trim(),
            Confirmed = ConfirmedBox.IsChecked == true,
            Rows = [.. _rows.Where(r => !string.IsNullOrWhiteSpace(r.CableType) || r.MaxBreakerA is not null)
                .Select(r => new CableRow { CableType = r.CableType.Trim(), MaxBreakerA = r.MaxBreakerA })],
        };
        IReadOnlyList<string> problems = table.Validate();
        if (problems.Count > 0)
        {
            MessageDialog.Show(this, "Bitte korrigieren:\n\n• " + string.Join("\n• ", problems), Title, StatusKind.Warning);
            return;
        }

        if (!_store.Save(table))
        {
            MessageDialog.Show(this, "Die Tabelle konnte nicht gespeichert werden. Details stehen im Protokoll.", Title, StatusKind.Error);
            return;
        }

        DialogResult = true;
    }
}
