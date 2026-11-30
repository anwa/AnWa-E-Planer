using System.Collections.ObjectModel;
using System.Windows;

using AnWaEPlaner.Core.Planning;

using AnWaSoft.Design.Wpf.Controls;
using AnWaSoft.Design.Wpf.Status;

namespace AnWaEPlaner.Windows;

/// <summary>Edits the minimum equipment table; the user enters and confirms the values of the standard.</summary>
public partial class MinimumEquipmentWindow : ChromeWindow
{
    private readonly IMinimumEquipmentStore _store;
    private readonly ObservableCollection<MinimumRow> _rows;

    public MinimumEquipmentWindow(IMinimumEquipmentStore store)
    {
        _store = store;
        InitializeComponent();
        MinimumEquipmentTable table = store.Table;
        _rows = [.. table.Rows.Select(r => new MinimumRow
        {
            RoomType = r.RoomType,
            UpToAreaM2 = r.UpToAreaM2,
            Sockets = r.Sockets,
            LightOutlets = r.LightOutlets,
            Data = r.Data,
            Tv = r.Tv,
            Telephone = r.Telephone,
        })];
        RowGrid.ItemsSource = _rows;
        SourceBox.Text = table.Source ?? string.Empty;
        ConfirmedBox.IsChecked = table.Confirmed;
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        // Finish a cell or row that is still being edited.
        RowGrid.CommitEdit();
        RowGrid.CommitEdit();
        if (System.Windows.Controls.Validation.GetHasError(RowGrid))
        {
            MessageDialog.Show(this, "Eine Zelle enthält keine gültige Zahl.", Title, StatusKind.Warning);
            return;
        }

        var table = new MinimumEquipmentTable
        {
            Source = string.IsNullOrWhiteSpace(SourceBox.Text) ? null : SourceBox.Text.Trim(),
            Confirmed = ConfirmedBox.IsChecked == true,
            Rows = [.. _rows.Where(r => !string.IsNullOrWhiteSpace(r.RoomType) || r.UpToAreaM2 is not null || r.Sockets is not null
                                        || r.LightOutlets is not null || r.Data is not null || r.Tv is not null || r.Telephone is not null)
                .Select(r =>
                {
                    r.RoomType = r.RoomType.Trim();
                    return r;
                })],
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
