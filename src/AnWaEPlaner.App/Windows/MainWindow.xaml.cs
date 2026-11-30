using System.Text.Json;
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
    private readonly DispatcherTimer _saveTimer;
    private readonly PlanningViewModel _planning;
    private bool _saveFailedReported;

    public MainWindow(ILogger<MainWindow> logger, ISettingsService settings, ILogFilePathProvider logPaths, ThemeService theme,
        ICatalogStore catalog, IProjectService projects)
    {
        _logger = logger;
        _settings = settings;
        _logPaths = logPaths;
        _theme = theme;
        _catalog = catalog;
        _projects = projects;

        InitializeComponent();
        Subtitle = Core.AppVersion.Current;

        // Changes are saved after a short pause, and at the latest when the window closes.
        _saveTimer = new DispatcherTimer { Interval = s_saveDelay };
        _saveTimer.Tick += (_, _) => SaveProject();

        _planning = new PlanningViewModel(LoadProject(), catalog);
        _planning.ProjectChanged += (_, _) =>
        {
            _saveTimer.Stop();
            _saveTimer.Start();
        };
        DataContext = _planning;
        Closing += (_, _) =>
        {
            if (_saveTimer.IsEnabled)
            {
                SaveProject();
            }
        };

        _catalog.Changed += OnCatalogChanged;
        Closed += (_, _) => _catalog.Changed -= OnCatalogChanged;
        Loaded += (_, _) => ShowCatalogIssues();

        _theme.EffectiveThemeChanged += OnEffectiveThemeChanged;
        Closed += (_, _) => _theme.EffectiveThemeChanged -= OnEffectiveThemeChanged;
        UpdateThemeButton();
    }

    // A project file that cannot be read is kept under another name, so that it is not overwritten.
    private Project LoadProject()
    {
        try
        {
            return _projects.Load();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _logger.LogError(ex, "The project {Path} could not be read.", _projects.ProjectPath);
            string kept = $"{_projects.ProjectPath}.unlesbar-{DateTime.Now:yyyyMMdd-HHmmss}";
            try
            {
                File.Move(_projects.ProjectPath, kept);
            }
            catch (Exception moveError) when (moveError is IOException or UnauthorizedAccessException)
            {
                _logger.LogError(moveError, "The unreadable project could not be renamed.");
                kept = _projects.ProjectPath;
            }

            Dispatcher.BeginInvoke(() => MessageDialog.Show(this,
                $"Das Projekt konnte nicht gelesen werden und wurde als\n{kept}\nbeiseitegelegt. Es beginnt ein leeres Projekt.\n\n{ex.Message}",
                "Projekt", StatusKind.Error));
            return new Project();
        }
    }

    private void SaveProject()
    {
        _saveTimer.Stop();
        if (_projects.Save(_planning.Project))
        {
            _saveFailedReported = false;
            return;
        }

        if (!_saveFailedReported)
        {
            _saveFailedReported = true;
            MessageDialog.Show(this, $"Das Projekt konnte nicht gespeichert werden:\n{_projects.ProjectPath}\n\nDetails stehen im Protokoll.", "Projekt", StatusKind.Error);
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

    private void OnCatalogChanged(object? sender, EventArgs e) => _planning.Reload();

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
        string name = NewRoomBox.Text.Trim();
        if (name.Length == 0)
        {
            name = $"Raum {_planning.Rooms.Count + 1}";
        }

        _planning.AddRoom(name);
        NewRoomBox.Clear();
        NewRoomBox.Focus();
    }

    private void OnRemoveRoomClick(object sender, RoutedEventArgs e)
    {
        if (_planning.SelectedRoom is not { } room)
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

    private void OnAddCombinationClick(object sender, RoutedEventArgs e) => _planning.SelectedRoom?.AddCombination();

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
        var window = new CatalogWindow(_catalog) { Owner = this };
        window.ShowDialog();
    }

    private void OnExportClick(object sender, RoutedEventArgs e)
    {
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

    private void OnAboutClick(object sender, RoutedEventArgs e)
    {
        var about = new AboutWindow(_settings, _logPaths) { Owner = this };
        about.ShowDialog();
    }

    #endregion
}
