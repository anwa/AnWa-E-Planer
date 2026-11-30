using System.Windows;
using System.Windows.Input;

using AnWaEPlaner.Core.Projects;
using AnWaEPlaner.Core.Services;

using AnWaSoft.Design.Wpf.Controls;
using AnWaSoft.Design.Wpf.Status;

using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace AnWaEPlaner.Windows;

/// <summary>A project chosen in the project dialog: its file and its content.</summary>
public sealed record ChosenProject(string Path, Project Project);

/// <summary>
/// Chooses the project: the last one (preselected, Enter opens it), one of the most recent, another project file, or
/// a new project.
/// </summary>
public partial class StartProjectWindow : ChromeWindow
{
    private readonly IProjectService _projects;
    private readonly ISettingsService _settings;
    private readonly ILogger _logger;
    private readonly Func<Window, bool>? _importData;

    private StartProjectWindow(IProjectService projects, ISettingsService settings, ILogger logger, Func<Window, bool>? importData)
    {
        _projects = projects;
        _settings = settings;
        _logger = logger;
        _importData = importData;
        InitializeComponent();
        DataButton.Visibility = importData is null ? Visibility.Collapsed : Visibility.Visible;
        FillList();
        Loaded += (_, _) =>
        {
            if (RecentList.ItemContainerGenerator.ContainerFromIndex(0) is UIElement first)
            {
                first.Focus();
            }
        };
    }

    private void FillList()
    {
        ISettingsService settings = _settings;
        IProjectService projects = _projects;

        // The recent projects that still exist; without any, the most recently changed projects of the folder.
        List<ProjectInfo> recent = [.. settings.Load().RecentProjects.Where(File.Exists).Select(TryInfo).OfType<ProjectInfo>()];
        if (recent.Count == 0)
        {
            recent = [.. projects.List().Take(AppSettings.MaxRecentProjects)];
        }

        RecentList.ItemsSource = recent.Select((p, i) => new Item(p, i == 0)).ToList();
        RecentList.SelectedIndex = recent.Count > 0 ? 0 : -1;
        EmptyText.Visibility = recent.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        OpenButton.IsEnabled = recent.Count > 0;
    }

    public ChosenProject? Result { get; private set; }

    /// <summary>Shows the dialog; null when it was cancelled. Without owner it is the start dialog of the application.</summary>
    public static ChosenProject? Choose(Window? owner, IProjectService projects, ISettingsService settings, ILogger logger, Func<Window, bool>? importData = null)
    {
        var window = new StartProjectWindow(projects, settings, logger, importData);
        if (owner is not null)
        {
            window.Owner = owner;
            window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            window.ShowInTaskbar = false;
        }
        else
        {
            // At start there is no main window yet: the dialog needs its own taskbar button, and it brings itself to the
            // front once, also when another process (for example the setup) started the application.
            window.CancelButton.Content = "Beenden";
            window.ShowInTaskbar = true;
            window.Topmost = true;
            window.ContentRendered += (_, _) =>
            {
                window.Activate();
                window.Topmost = false;
            };
        }

        return window.ShowDialog() == true ? window.Result : null;
    }

    private sealed record Item(ProjectInfo Info, bool Last)
    {
        public string Name => Info.Name;

        public string Details => string.Join(" · ", new[]
        {
            Last ? "Zuletzt geöffnet" : null,
            Info.Address,
            Info.RoomCount == 1 ? "1 Raum" : $"{Info.RoomCount} Räume",
            $"geändert {Info.ModifiedAt:g}",
        }.Where(s => !string.IsNullOrWhiteSpace(s)));
    }

    private ProjectInfo? TryInfo(string path)
    {
        try
        {
            return _projects.Load(path).Info(path);
        }
        catch (IOException ex)
        {
            _logger.LogWarning(ex, "Recent project {Path} skipped.", path);
            return null;
        }
    }

    private void OnOpenClick(object sender, RoutedEventArgs e)
    {
        if (RecentList.SelectedItem is Item item)
        {
            Open(item.Info.Path);
        }
    }

    private void OnListDoubleClick(object sender, MouseButtonEventArgs e) => OnOpenClick(sender, e);

    private void OnOtherClick(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(_projects.DirectoryPath);
        var dialog = new OpenFileDialog
        {
            Title = "Projekt öffnen",
            Filter = "AnWa-E-Planer-Projekt (*.json)|*.json",
            InitialDirectory = _projects.DirectoryPath,
            CheckFileExists = true,
        };
        if (dialog.ShowDialog(this) == true)
        {
            Open(dialog.FileName);
        }
    }

    /// <summary>Exports or imports the data, for example on a new PC before the first project is opened.</summary>
    private void OnDataClick(object sender, RoutedEventArgs e)
    {
        if (_importData?.Invoke(this) == true)
        {
            FillList();
        }
    }

    private void OnNewClick(object sender, RoutedEventArgs e)
    {
        var info = new ProjectInfoWindow("Neues Projekt", "Mein Haus", null, null, isNew: true) { Owner = this };
        if (info.ShowDialog() != true)
        {
            return;
        }

        try
        {
            var project = new Project { Name = info.ProjectName, Address = info.Address, Notes = info.Notes };
            Result = new ChosenProject(_projects.Create(project), project);
            DialogResult = true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "Error creating a project.");
            MessageDialog.Show(this, $"Das Projekt konnte nicht angelegt werden.\n\n{ex.Message}", Title, StatusKind.Error);
        }
    }

    private void Open(string path)
    {
        try
        {
            Result = new ChosenProject(path, _projects.Load(path));
            DialogResult = true;
        }
        catch (IOException ex)
        {
            _logger.LogError(ex, "Error opening the project {Path}.", path);
            MessageDialog.Show(this, ex.Message, Title, StatusKind.Error);
        }
    }
}
