using System.Windows;

using AnWaEPlaner.Core.Catalog;
using AnWaEPlaner.Core.Planning;
using AnWaEPlaner.Core.Services;

using AnWaSoft.Design.Wpf.Controls;
using AnWaSoft.Design.Wpf.Status;

using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace AnWaEPlaner.Windows;

/// <summary>
/// Exports the master data and the projects into a ZIP file and imports such a file, for working on another PC.
/// After an import the catalog, the stock and the tables are loaded again; <see cref="Imported"/> tells the caller to
/// load its project again.
/// </summary>
public partial class DataTransferWindow : ChromeWindow
{
    private readonly DataTransfer _transfer;
    private readonly ICatalogStore _catalog;
    private readonly IMinimumEquipmentStore _minimum;
    private readonly ICableTableStore _cables;
    private readonly ILogger _logger;
    private string? _importPath;

    public DataTransferWindow(DataTransfer transfer, ICatalogStore catalog, IMinimumEquipmentStore minimum, ICableTableStore cables, ILogger logger)
    {
        _transfer = transfer;
        _catalog = catalog;
        _minimum = minimum;
        _cables = cables;
        _logger = logger;
        InitializeComponent();
    }

    /// <summary>True when data were imported.</summary>
    public bool Imported { get; private set; }

    private void OnExportClick(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Daten exportieren",
            Filter = "AnWa-E-Planer-Daten (*.zip)|*.zip",
            FileName = $"AnWa-E-Planer-Daten-{DateTime.Now:yyyy-MM-dd}.zip",
            AddExtension = true,
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            TransferContents contents = _transfer.Export(dialog.FileName, ExportProjectsBox.IsChecked == true);
            MessageDialog.Show(this, $"Exportiert nach:\n{dialog.FileName}\n\n{Describe(contents)}", Title, StatusKind.Ok);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "The data export to {Path} failed.", dialog.FileName);
            MessageDialog.Show(this, $"Der Export ist fehlgeschlagen:\n{ex.Message}", Title, StatusKind.Error);
        }
    }

    private void OnChooseImportClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Daten importieren",
            Filter = "AnWa-E-Planer-Daten (*.zip)|*.zip",
            CheckFileExists = true,
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            TransferContents contents = _transfer.Read(dialog.FileName);
            IReadOnlyList<string> existing = _transfer.ExistingProjects(contents);
            _importPath = dialog.FileName;
            ImportText.Text = $"{Path.GetFileName(dialog.FileName)}, exportiert am {contents.CreatedAt.LocalDateTime:g} mit Version {contents.AppVersion}.\n\n{Describe(contents)}";
            ImportProjectsBox.Content = contents.Projects.Count == 1 ? "1 Projekt übernehmen" : $"{contents.Projects.Count} Projekte übernehmen";
            ImportProjectsBox.IsEnabled = contents.Projects.Count > 0;
            ImportProjectsBox.IsChecked = contents.Projects.Count > 0;
            ReplaceText.Text = existing.Count == 0
                ? "Keines dieser Projekte gibt es auf diesem PC schon."
                : $"Ersetzt werden: {string.Join(", ", existing.Select(Path.GetFileNameWithoutExtension))}";
            ImportPanel.Visibility = Visibility.Visible;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _logger.LogWarning(ex, "The data file {Path} cannot be imported.", dialog.FileName);
            _importPath = null;
            ImportPanel.Visibility = Visibility.Collapsed;
            MessageDialog.Show(this, $"Die Datei kann nicht importiert werden:\n{ex.Message}", Title, StatusKind.Error);
        }
    }

    private void OnImportClick(object sender, RoutedEventArgs e)
    {
        if (_importPath is null)
        {
            return;
        }

        bool projects = ImportProjectsBox.IsChecked == true;
        string question = "Die Stammdaten dieses PCs werden durch die der Datei ersetzt"
            + (projects ? ", und ihre Projekte werden übernommen." : ".")
            + " Vorher wird eine Sicherung angelegt. Importieren?";
        if (!MessageDialog.Confirm(this, question, Title, "Importieren", "Abbrechen", StatusKind.Warning))
        {
            return;
        }

        try
        {
            ImportResult result = _transfer.Import(_importPath, projects);
            Imported = true;
            _catalog.Load();
            _minimum.Load();
            _cables.Load();
            MessageDialog.Show(this, $"Importiert{(projects ? $": {result.ProjectCount} Projekt(e)" : string.Empty)}.\n\nSicherung der vorherigen Daten:\n{result.BackupPath}", Title, StatusKind.Ok);
            DialogResult = true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _logger.LogError(ex, "The data import from {Path} failed.", _importPath);
            MessageDialog.Show(this, $"Der Import ist fehlgeschlagen:\n{ex.Message}\n\nWurde vorher schon eine Sicherung angelegt, liegt sie im Ordner:\n{_transfer.BackupFolder}", Title, StatusKind.Error);
        }
    }

    private static string Describe(TransferContents contents)
    {
        string master = contents.MasterData.Count == 0
            ? "Stammdaten: keine eigenen (es gelten die mitgelieferten Daten)"
            : "Stammdaten: " + string.Join(", ", contents.MasterData);
        string projects = contents.Projects.Count == 0
            ? "Projekte: keine"
            : $"Projekte ({contents.Projects.Count}): " + string.Join(", ", contents.Projects.Select(Path.GetFileNameWithoutExtension));
        return master + "\n" + projects;
    }
}
