using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

using AnWaEPlaner.Core.Catalog;
using AnWaEPlaner.Core.Logging;
using AnWaEPlaner.Core.Planning;
using AnWaEPlaner.Core.Projects;
using AnWaEPlaner.Core.Services;
using AnWaEPlaner.Services;
using AnWaEPlaner.ViewModels;

using AnWaSoft.Design.Wpf.Controls;
using AnWaSoft.Design.Wpf.Status;
using AnWaSoft.Design.Wpf.Theming;

using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace AnWaEPlaner.Windows;

public partial class MainWindow : ChromeWindow
{
    private static readonly TimeSpan s_saveDelay = TimeSpan.FromMilliseconds(600);

    private readonly ILogger<MainWindow> _logger;
    private readonly ISettingsService _settings;
    private readonly ILogFilePathProvider _logPaths;
    private readonly ThemeService _theme;
    private readonly ICatalogStore _catalog;
    private readonly IProjectService _projects;
    private readonly IMinimumEquipmentStore _minimum;
    private readonly ICableTableStore _cables;
    private readonly DispatcherTimer _saveTimer;
    private PlanningViewModel? _planning;
    private string? _projectPath;
    private bool _saveFailedReported;

    public MainWindow(ILogger<MainWindow> logger, ISettingsService settings, ILogFilePathProvider logPaths, ThemeService theme,
        ICatalogStore catalog, IProjectService projects, IMinimumEquipmentStore minimum, ICableTableStore cables)
    {
        _minimum = minimum;
        _cables = cables;
        _logger = logger;
        _settings = settings;
        _logPaths = logPaths;
        _theme = theme;
        _catalog = catalog;
        _projects = projects;

        InitializeComponent();
        Subtitle = Core.AppVersion.Current;

        // Changes are saved after a short pause, and at the latest when the project is switched or the window closes.
        _saveTimer = new DispatcherTimer { Interval = s_saveDelay };
        _saveTimer.Tick += (_, _) => SaveProject();
        Closing += (_, _) => FlushPendingSave();

        _catalog.Changed += OnCatalogChanged;
        Closed += (_, _) => _catalog.Changed -= OnCatalogChanged;
        _minimum.Changed += OnCatalogChanged;
        Closed += (_, _) => _minimum.Changed -= OnCatalogChanged;
        Loaded += (_, _) => ShowCatalogIssues();

        _theme.EffectiveThemeChanged += OnEffectiveThemeChanged;
        Closed += (_, _) => _theme.EffectiveThemeChanged -= OnEffectiveThemeChanged;
        UpdateThemeButton();

        PaneLayout.Attach(this, settings, "Main", RoomsColumn, RoomColumn, MaterialColumn);
    }

    /// <summary>Shows a project; the previous one is saved first. Called before the window is shown and on a switch.</summary>
    public void OpenProject(string path, Project project)
    {
        FlushPendingSave();
        if (_planning is not null)
        {
            _planning.ProjectChanged -= OnProjectChanged;
        }

        _projectPath = path;
        _saveFailedReported = false;
        _planning = new PlanningViewModel(project, _catalog, _minimum);
        _planning.ProjectChanged += OnProjectChanged;
        DataContext = _planning;
        UpdateTitle();

        AppSettings settings = _settings.Load();
        settings.AddRecentProject(path);
        if (!_settings.Save(settings))
        {
            _logger.LogWarning("The recent projects could not be saved.");
        }

        _logger.LogInformation("Project {Path} opened.", path);
    }

    private void UpdateTitle() => Title = _planning is null ? "AnWa-E-Planer" : $"AnWa-E-Planer – {_planning.Project.Name}";

    private void OnProjectChanged(object? sender, EventArgs e)
    {
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private void FlushPendingSave()
    {
        if (_saveTimer.IsEnabled)
        {
            SaveProject();
        }
    }

    private void SaveProject()
    {
        _saveTimer.Stop();
        if (_planning is null || _projectPath is null || _projects.Save(_projectPath, _planning.Project))
        {
            _saveFailedReported = false;
            return;
        }

        if (!_saveFailedReported)
        {
            _saveFailedReported = true;
            MessageDialog.Show(this, $"Das Projekt konnte nicht gespeichert werden:\n{_projectPath}\n\nDetails stehen im Protokoll.", "Projekt", StatusKind.Error);
        }
    }

    private void ShowCatalogIssues()
    {
        if (_catalog.Issues.Count > 0)
        {
            MessageDialog.Show(this, "Einige Katalogeinträge konnten nicht geladen werden:\n\n• " + string.Join("\n• ", _catalog.Issues),
                "Gerätedatenbank", StatusKind.Warning);
        }
    }

    private void OnCatalogChanged(object? sender, EventArgs e) => _planning?.Reload();

    #region Rooms and combinations

    private void OnAddRoomClick(object sender, RoutedEventArgs e) => AddRoom();

    private void OnNewRoomKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            AddRoom();
            e.Handled = true;
        }
    }

    private void AddRoom()
    {
        if (_planning is null)
        {
            return;
        }

        string name = NewRoomBox.Text.Trim();
        if (name.Length == 0)
        {
            name = $"Raum {_planning.Rooms.Count + 1}";
        }

        string floor = NewRoomFloorBox.SelectedItem as string ?? _planning.SelectedRoom?.Floor ?? _planning.Project.Floors[0];
        _planning.AddRoom(name, floor);
        NewRoomBox.Clear();
        NewRoomBox.Focus();
    }

    private void OnRemoveRoomClick(object sender, RoutedEventArgs e)
    {
        if (_planning?.SelectedRoom is not { } room)
        {
            return;
        }

        string text = room.Combinations.Count == 0
            ? $"Den Raum „{room.Name}“ löschen?"
            : $"Den Raum „{room.Name}“ mit {room.Combinations.Count} Kombination(en) löschen?";
        if (MessageDialog.Confirm(this, text, "Raum löschen", "Löschen", "Abbrechen", StatusKind.Warning))
        {
            _planning.RemoveRoom(room);
        }
    }

    private void OnAddCombinationClick(object sender, RoutedEventArgs e) => _planning?.SelectedRoom?.AddCombination();

    private void OnAddEquipmentClick(object sender, RoutedEventArgs e)
    {
        if (NewEquipmentKindBox.SelectedValue is EquipmentKind kind)
        {
            _planning?.SelectedRoom?.AddEquipment(kind);
        }
    }

    private void OnRemoveEquipmentClick(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is EquipmentItemViewModel item)
        {
            item.Room.RemoveEquipment(item);
        }
    }

    private void OnFloorsClick(object sender, RoutedEventArgs e)
    {
        if (_planning is null)
        {
            return;
        }

        var window = new FloorsWindow(_planning.Project) { Owner = this };
        if (window.ShowDialog() == true)
        {
            _planning.SetFloors(window.Floors, window.Renames);
        }
    }

    private Point _dragStart;
    private CombinationViewModel? _dragCandidate;

    private void OnCombinationHandleMouseDown(object sender, MouseButtonEventArgs e)
    {
        _dragStart = e.GetPosition(this);
        _dragCandidate = (sender as FrameworkElement)?.DataContext as CombinationViewModel;
        if (_dragCandidate is not null && sender is UIElement handle)
        {
            // The handle is small; the capture keeps the mouse moves coming when the mouse leaves it.
            handle.CaptureMouse();
            e.Handled = true;
        }
    }

    private void OnCombinationHandleMouseUp(object sender, MouseButtonEventArgs e)
    {
        _dragCandidate = null;
        (sender as UIElement)?.ReleaseMouseCapture();
    }

    /// <summary>Starts dragging a combination once the mouse has moved far enough with the button pressed.</summary>
    private void OnCombinationHandleMouseMove(object sender, MouseEventArgs e)
    {
        if (_dragCandidate is not { } combination || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        Vector moved = e.GetPosition(this) - _dragStart;
        if (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        _dragCandidate = null;
        ((UIElement)sender).ReleaseMouseCapture();
        combination.IsDragged = true;
        try
        {
            DragDrop.DoDragDrop((DependencyObject)sender, new DataObject(typeof(CombinationViewModel), combination), DragDropEffects.Move);
        }
        finally
        {
            combination.IsDragged = false;
            foreach (CombinationViewModel other in combination.Room.Combinations)
            {
                other.DropAbove = false;
                other.DropBelow = false;
            }
        }
    }

    /// <summary>The dragged combination and the combination under the mouse, when both belong to the same room.</summary>
    private static (CombinationViewModel Dragged, CombinationViewModel Target)? DropPair(object sender, DragEventArgs e) =>
        e.Data.GetData(typeof(CombinationViewModel)) is CombinationViewModel dragged
        && (sender as FrameworkElement)?.DataContext is CombinationViewModel target
        && dragged.Room == target.Room
            ? (dragged, target)
            : null;

    private void OnCombinationDragOver(object sender, DragEventArgs e)
    {
        e.Effects = DragDropEffects.None;
        if (DropPair(sender, e) is var (dragged, target))
        {
            e.Effects = DragDropEffects.Move;
            int from = dragged.Room.Combinations.IndexOf(dragged);
            int to = dragged.Room.Combinations.IndexOf(target);
            target.DropAbove = to < from;
            target.DropBelow = to > from;
        }

        e.Handled = true;
    }

    private void OnCombinationDragLeave(object sender, DragEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is CombinationViewModel target)
        {
            target.DropAbove = false;
            target.DropBelow = false;
        }
    }

    private void OnCombinationDrop(object sender, DragEventArgs e)
    {
        if (DropPair(sender, e) is var (dragged, target))
        {
            target.DropAbove = false;
            target.DropBelow = false;
            dragged.Room.MoveCombination(dragged, target);
        }

        e.Handled = true;
    }

    /// <summary>Scrolls the room while a combination is dragged near its upper or lower edge.</summary>
    private void OnRoomScrollDragOver(object sender, DragEventArgs e)
    {
        if (sender is not System.Windows.Controls.ScrollViewer scroll || !e.Data.GetDataPresent(typeof(CombinationViewModel)))
        {
            return;
        }

        const double edge = 48;
        double y = e.GetPosition(scroll).Y;
        if (y < edge)
        {
            scroll.ScrollToVerticalOffset(scroll.VerticalOffset - ((edge - y) / 2));
        }
        else if (y > scroll.ViewportHeight - edge)
        {
            scroll.ScrollToVerticalOffset(scroll.VerticalOffset + ((y - (scroll.ViewportHeight - edge)) / 2));
        }
    }

    /// <summary>Outside a combination card nothing is dropped.</summary>
    private void OnRoomScrollDragOverEmpty(object sender, DragEventArgs e)
    {
        e.Effects = DragDropEffects.None;
        e.Handled = true;
    }

    private void OnMoveCombinationUpClick(object sender, RoutedEventArgs e) => MoveCombinationBy(sender, -1);

    private void OnMoveCombinationDownClick(object sender, RoutedEventArgs e) => MoveCombinationBy(sender, 1);

    private static void MoveCombinationBy(object sender, int step)
    {
        if ((sender as FrameworkElement)?.DataContext is CombinationViewModel combination)
        {
            int to = combination.Room.Combinations.IndexOf(combination) + step;
            if (to >= 0 && to < combination.Room.Combinations.Count)
            {
                combination.Room.MoveCombination(combination, combination.Room.Combinations[to]);
            }
        }
    }

    private void OnRemoveCombinationClick(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is CombinationViewModel combination
            && MessageDialog.Confirm(this, $"Die Kombination „{combination.Location}“ löschen?", "Kombination löschen", "Löschen", "Abbrechen", StatusKind.Warning))
        {
            combination.Room.RemoveCombination(combination);
        }
    }

    #endregion

    #region Title bar

    private void OnCatalogClick(object sender, RoutedEventArgs e)
    {
        var window = new CatalogWindow(_catalog, _settings, _cables) { Owner = this };
        window.ShowDialog();
    }

    private void OnBoardClick(object sender, RoutedEventArgs e)
    {
        if (_planning is null)
        {
            return;
        }

        var board = new BoardViewModel(_planning.Project, _catalog, _cables);
        board.Changed += OnProjectChanged;
        var window = new BoardWindow(board, _cables, _settings) { Owner = this };
        window.ShowDialog();
        board.Changed -= OnProjectChanged;

        // Circuits may have been added, renamed or deleted; the rooms show them.
        _planning.Reload();
        _planning.Changed();
    }

    private void OnOrderClick(object sender, RoutedEventArgs e)
    {
        if (_planning is null)
        {
            return;
        }

        var window = new OrderWindow(_planning.Project, OrderList.Build(_planning.BuildMaterialList()), _logger) { Owner = this };
        window.ShowDialog();
    }

    private void OnMinimumClick(object sender, RoutedEventArgs e)
    {
        var window = new MinimumEquipmentWindow(_minimum) { Owner = this };
        window.ShowDialog();
    }

    private void OnSwitchProjectClick(object sender, RoutedEventArgs e)
    {
        FlushPendingSave();
        if (StartProjectWindow.Choose(this, _projects, _settings, _logger, ((App)Application.Current).ShowDataTransfer) is { } chosen)
        {
            OpenProject(chosen.Path, chosen.Project);
        }
    }

    /// <summary>
    /// Exports or imports the data. Pending changes are saved first; after an import the open project is loaded again
    /// from its file, which the import may have replaced.
    /// </summary>
    private void OnDataTransferClick(object sender, RoutedEventArgs e)
    {
        FlushPendingSave();
        if (!((App)Application.Current).ShowDataTransfer(this))
        {
            return;
        }

        if (_projectPath is not null && File.Exists(_projectPath))
        {
            try
            {
                OpenProject(_projectPath, _projects.Load(_projectPath));
                return;
            }
            catch (IOException ex)
            {
                _logger.LogError(ex, "The project {Path} could not be loaded again after the import.", _projectPath);
            }
        }

        OnSwitchProjectClick(sender, e);
    }

    private void OnProjectInfoClick(object sender, RoutedEventArgs e)
    {
        if (_planning is null)
        {
            return;
        }

        Project project = _planning.Project;
        var window = new ProjectInfoWindow("Projektdaten", project.Name, project.Address, project.Notes, isNew: false) { Owner = this };
        if (window.ShowDialog() != true)
        {
            return;
        }

        project.Name = window.ProjectName;
        project.Address = window.Address;
        project.Notes = window.Notes;
        UpdateTitle();
        SaveProject();
    }

    private void OnExportClick(object sender, RoutedEventArgs e)
    {
        if (_planning is null)
        {
            return;
        }

        var dialog = new OpenFolderDialog { Title = "Ordner für Materialliste.csv und Raumliste.csv" };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        string material = Path.Combine(dialog.FolderName, "Materialliste.csv");
        string rooms = Path.Combine(dialog.FolderName, "Raumliste.csv");
        if ((File.Exists(material) || File.Exists(rooms))
            && !MessageDialog.Confirm(this, "Materialliste.csv oder Raumliste.csv gibt es in diesem Ordner schon. Ersetzen?", "CSV-Export", "Ersetzen", "Abbrechen", StatusKind.Warning))
        {
            return;
        }

        try
        {
            MaterialList list = _planning.BuildMaterialList();
            CsvExport.Write(material, CsvExport.MaterialList(list));
            CsvExport.Write(rooms, CsvExport.RoomList(list));
            MessageDialog.Show(this, $"Exportiert:\n{material}\n{rooms}", "CSV-Export", StatusKind.Ok);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "The CSV export to {Folder} failed.", dialog.FolderName);
            MessageDialog.Show(this, $"Der Export ist fehlgeschlagen:\n{ex.Message}", "CSV-Export", StatusKind.Error);
        }
    }

    private void OnThemeClick(object sender, RoutedEventArgs e)
    {
        ThemePreference next = ThemeService.Next(_theme.Preference);
        _theme.Apply(next);

        AppSettings settings = _settings.Load();
        settings.Theme = ThemeMapping.ToAppTheme(next);
        if (!_settings.Save(settings))
        {
            _logger.LogWarning("The theme could not be saved.");
        }

        UpdateThemeButton();
    }

    private void OnEffectiveThemeChanged(object? sender, bool dark) => UpdateThemeButton();

    private void UpdateThemeButton()
    {
        ThemeIcon.Kind = ThemeService.IconFor(_theme.Preference);
        ThemeButton.ToolTip = _theme.Preference switch
        {
            ThemePreference.Light => "Design: hell (klicken für dunkel)",
            ThemePreference.Dark => "Design: dunkel (klicken für System)",
            _ => $"Design: System, derzeit {(_theme.IsDark ? "dunkel" : "hell")} (klicken für hell)",
        };
    }

    private void OnManualClick(object sender, RoutedEventArgs e) => ManualService.Open(this);

    private void OnAboutClick(object sender, RoutedEventArgs e)
    {
        var about = new AboutWindow(_settings, _logPaths) { Owner = this };
        about.ShowDialog();
    }

    #endregion
}
