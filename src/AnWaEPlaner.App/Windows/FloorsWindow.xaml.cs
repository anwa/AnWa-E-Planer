using System.Collections.ObjectModel;
using System.Windows;

using AnWaEPlaner.Core.Projects;
using AnWaEPlaner.ViewModels;

using AnWaSoft.Design.Wpf.Controls;
using AnWaSoft.Design.Wpf.Status;

namespace AnWaEPlaner.Windows;

/// <summary>A floor in the floors dialog: its name before and after editing.</summary>
public sealed class FloorEdit(string? original, string name, int rooms) : ObservableObject
{
    private string _name = name;

    public string? Original { get; } = original;

    public int Rooms { get; } = rooms;

    public string RoomText => Rooms == 1 ? "1 Raum" : $"{Rooms} Räume";

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }
}

/// <summary>Adds, renames, orders and deletes the floors of a project.</summary>
public partial class FloorsWindow : ChromeWindow
{
    private readonly ObservableCollection<FloorEdit> _floors;

    public FloorsWindow(Project project)
    {
        InitializeComponent();
        _floors = [.. project.Floors.Select(f => new FloorEdit(f, f, project.Rooms.Count(r => string.Equals(r.Floor, f, StringComparison.CurrentCultureIgnoreCase))))];
        FloorList.ItemsSource = _floors;
        FloorList.SelectedIndex = 0;
    }

    /// <summary>The floors in their new order.</summary>
    public IReadOnlyList<string> Floors => [.. _floors.Select(f => f.Name.Trim())];

    /// <summary>Old name → new name of the renamed floors.</summary>
    public IReadOnlyDictionary<string, string> Renames =>
        _floors.Where(f => f.Original is not null && f.Original != f.Name.Trim()).ToDictionary(f => f.Original!, f => f.Name.Trim());

    private void OnAddClick(object sender, RoutedEventArgs e)
    {
        string name = NewFloorBox.Text.Trim();
        if (name.Length == 0)
        {
            return;
        }

        _floors.Add(new FloorEdit(null, name, 0));
        FloorList.SelectedIndex = _floors.Count - 1;
        NewFloorBox.Clear();
    }

    private void OnUpClick(object sender, RoutedEventArgs e) => Move(-1);

    private void OnDownClick(object sender, RoutedEventArgs e) => Move(1);

    private void Move(int step)
    {
        int index = FloorList.SelectedIndex;
        if (index < 0 || index + step < 0 || index + step >= _floors.Count)
        {
            return;
        }

        _floors.Move(index, index + step);
        FloorList.SelectedIndex = index + step;
    }

    private void OnDeleteClick(object sender, RoutedEventArgs e)
    {
        if (FloorList.SelectedItem is not FloorEdit floor)
        {
            return;
        }

        if (floor.Rooms > 0)
        {
            MessageDialog.Show(this, $"Im Geschoss „{floor.Name}“ liegen noch {floor.RoomText}. Verschiebe sie zuerst in ein anderes Geschoss.", Title, StatusKind.Warning);
            return;
        }

        if (_floors.Count == 1)
        {
            MessageDialog.Show(this, "Ein Projekt braucht mindestens ein Geschoss.", Title, StatusKind.Warning);
            return;
        }

        _floors.Remove(floor);
    }

    private void OnOkClick(object sender, RoutedEventArgs e)
    {
        IReadOnlyList<string> names = Floors;
        if (names.Any(n => n.Length == 0))
        {
            MessageDialog.Show(this, "Jedes Geschoss braucht einen Namen.", Title, StatusKind.Warning);
            return;
        }

        if (names.Distinct(StringComparer.CurrentCultureIgnoreCase).Count() != names.Count)
        {
            MessageDialog.Show(this, "Zwei Geschosse haben denselben Namen.", Title, StatusKind.Warning);
            return;
        }

        DialogResult = true;
    }
}
