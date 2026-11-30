using System.IO.Compression;
using System.Text.Json;

using AnWaEPlaner.Core.Catalog;
using AnWaEPlaner.Core.Planning;
using AnWaEPlaner.Core.Projects;

using Microsoft.Extensions.Logging;

namespace AnWaEPlaner.Core.Services;

/// <summary>Description of a data archive, stored in it as <c>manifest.json</c>.</summary>
public sealed class TransferManifest
{
    public const string FormatName = "AnWa-E-Planer-Daten";

    public const int CurrentFormatVersion = 1;

    public string Format { get; set; } = FormatName;

    public int FormatVersion { get; set; } = CurrentFormatVersion;

    /// <summary>Version of the application that wrote the archive.</summary>
    public string AppVersion { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>What a data archive contains: the master data by their German names and the project files.</summary>
public sealed record TransferContents(DateTimeOffset CreatedAt, string AppVersion, IReadOnlyList<string> MasterData, IReadOnlyList<string> Projects);

/// <summary>Result of an import: the backup of the data before it and the number of projects written.</summary>
public sealed record ImportResult(string BackupPath, int ProjectCount);

/// <summary>
/// Moves the user data to another PC: the master data (own catalog entries, stock, minimum equipment table, cable
/// table) and optionally the projects, in one ZIP archive. Settings such as the theme and the pane widths belong to the
/// PC and are not transferred. An import replaces the master data, so that they equal the archive (a table the archive
/// does not hold falls back to the shipped one); projects are added, and a project with the same file name is
/// replaced. Before an import, all current data are saved as a backup archive in the folder <c>Backups</c>.
/// </summary>
public sealed class DataTransfer(IUserDataLocation userData, ILogger<DataTransfer> logger)
{
    public const string ManifestEntry = "manifest.json";

    public const string BackupFolderName = "Backups";

    private const string ProjectsPrefix = ProjectService.FolderName + "/";

    /// <summary>An entry larger than this is not a file of the application.</summary>
    private const long MaxEntryBytes = 64L * 1024 * 1024;

    private static readonly MasterFile[] s_masterFiles =
    [
        new($"Catalog/{CatalogStore.OwnFileName}", "Eigene Artikel der Gerätedatenbank", typeof(CatalogFile)),
        new($"Catalog/{CatalogStore.InventoryFileName}", "Mein Bestand", typeof(Dictionary<string, int>)),
        new(MinimumEquipmentStore.FileName, "Mindestausstattung (DIN 18015-2)", typeof(MinimumEquipmentTable)),
        new(CableTableStore.FileName, "Kabeltabelle", typeof(CableTable)),
    ];

    private readonly string _root = userData.DirectoryPath;

    public string BackupFolder => Path.Combine(_root, BackupFolderName);

    /// <summary>Writes the archive; an existing file is replaced only once the new archive is complete.</summary>
    public TransferContents Export(string zipPath, bool includeProjects)
    {
        var manifest = new TransferManifest { AppVersion = Core.AppVersion.Current, CreatedAt = DateTimeOffset.Now };
        var master = new List<string>();
        var projects = new List<string>();
        string temp = zipPath + ".tmp";
        File.Delete(temp);
        using (ZipArchive zip = ZipFile.Open(temp, ZipArchiveMode.Create))
        {
            WriteEntry(zip, ManifestEntry, JsonSerializer.SerializeToUtf8Bytes(manifest, JsonFile.Options));
            foreach (MasterFile file in s_masterFiles.Where(f => File.Exists(LocalPath(f.Entry))))
            {
                WriteEntry(zip, file.Entry, File.ReadAllBytes(LocalPath(file.Entry)));
                master.Add(file.Name);
            }

            string projectFolder = Path.Combine(_root, ProjectService.FolderName);
            if (includeProjects && Directory.Exists(projectFolder))
            {
                foreach (string path in Directory.EnumerateFiles(projectFolder, "*.json").Order(StringComparer.OrdinalIgnoreCase))
                {
                    string name = Path.GetFileName(path);
                    WriteEntry(zip, ProjectsPrefix + name, File.ReadAllBytes(path));
                    projects.Add(name);
                }
            }
        }

        File.Move(temp, zipPath, overwrite: true);
        logger.LogInformation("Data exported to {Path}: {MasterCount} master data files, {ProjectCount} projects.", zipPath, master.Count, projects.Count);
        return new TransferContents(manifest.CreatedAt, manifest.AppVersion, master, projects);
    }

    /// <summary>
    /// Reads and checks the archive: the manifest, only known entries, and every file readable as what it is.
    /// Throws <see cref="InvalidDataException"/> with a German message when the archive cannot be imported.
    /// </summary>
    public TransferContents Read(string zipPath) => Check(zipPath).Contents;

    /// <summary>Project files of the archive that exist on this PC and would be replaced.</summary>
    public IReadOnlyList<string> ExistingProjects(TransferContents contents)
    {
        ArgumentNullException.ThrowIfNull(contents);
        string folder = Path.Combine(_root, ProjectService.FolderName);
        return [.. contents.Projects.Where(name => File.Exists(Path.Combine(folder, name)))];
    }

    /// <summary>Checks the archive, saves the current data as a backup, and writes the data of the archive.</summary>
    public ImportResult Import(string zipPath, bool includeProjects)
    {
        (TransferContents contents, Dictionary<string, byte[]> entries) = Check(zipPath);

        Directory.CreateDirectory(BackupFolder);
        string backup = Path.Combine(BackupFolder, $"Sicherung-{DateTime.Now:yyyy-MM-dd-HHmmss}.zip");
        Export(backup, includeProjects: true);

        foreach (MasterFile file in s_masterFiles)
        {
            string target = LocalPath(file.Entry);
            if (entries.TryGetValue(file.Entry, out byte[]? bytes))
            {
                WriteAtomically(target, bytes);
            }
            else if (File.Exists(target))
            {
                File.Delete(target);
            }
        }

        int projectCount = 0;
        if (includeProjects)
        {
            foreach ((string entry, byte[] bytes) in entries.Where(e => e.Key.StartsWith(ProjectsPrefix, StringComparison.Ordinal)))
            {
                WriteAtomically(LocalPath(entry), bytes);
                projectCount++;
            }
        }

        logger.LogInformation("Data imported from {Path} (written {AppVersion} on {CreatedAt}); backup {Backup}, {ProjectCount} projects.",
            zipPath, contents.AppVersion, contents.CreatedAt, backup, projectCount);
        return new ImportResult(backup, projectCount);
    }

    private (TransferContents Contents, Dictionary<string, byte[]> Entries) Check(string zipPath)
    {
        ZipArchive zip;
        try
        {
            zip = ZipFile.OpenRead(zipPath);
        }
        catch (InvalidDataException ex)
        {
            throw new InvalidDataException("Die Datei ist kein ZIP-Archiv.", ex);
        }

        using (zip)
        {
            var entries = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            foreach (ZipArchiveEntry entry in zip.Entries.Where(e => !e.FullName.EndsWith('/')))
            {
                if (entry.Length > MaxEntryBytes)
                {
                    throw new InvalidDataException($"{entry.FullName} ist zu groß für eine Datei von AnWa-E-Planer.");
                }

                using Stream stream = entry.Open();
                using var buffer = new MemoryStream();
                stream.CopyTo(buffer);
                if (!entries.TryAdd(entry.FullName, buffer.ToArray()))
                {
                    throw new InvalidDataException($"{entry.FullName} steht mehrfach im Archiv.");
                }
            }

            if (!entries.TryGetValue(ManifestEntry, out byte[]? manifestBytes))
            {
                throw new InvalidDataException("Die Datei ist kein Datenexport von AnWa-E-Planer (manifest.json fehlt).");
            }

            TransferManifest manifest = Parse<TransferManifest>(ManifestEntry, manifestBytes)
                ?? throw new InvalidDataException("manifest.json ist leer.");
            if (manifest.Format != TransferManifest.FormatName)
            {
                throw new InvalidDataException("Die Datei ist kein Datenexport von AnWa-E-Planer.");
            }

            if (manifest.FormatVersion > TransferManifest.CurrentFormatVersion)
            {
                throw new InvalidDataException($"Der Export stammt von einer neueren Version ({manifest.AppVersion}). Bitte AnWa-E-Planer aktualisieren.");
            }

            var master = new List<string>();
            var projects = new List<string>();
            foreach ((string name, byte[] bytes) in entries.Where(e => e.Key != ManifestEntry))
            {
                if (s_masterFiles.FirstOrDefault(f => f.Entry == name) is { } file)
                {
                    _ = Parse(name, bytes, file.Type) ?? throw new InvalidDataException($"{name} ist leer.");
                    master.Add(file.Name);
                }
                else if (IsProjectEntry(name))
                {
                    _ = Parse<Project>(name, bytes) ?? throw new InvalidDataException($"{name} ist leer.");
                    projects.Add(name[ProjectsPrefix.Length..]);
                }
                else
                {
                    throw new InvalidDataException($"{name} gehört nicht zu einem Datenexport von AnWa-E-Planer.");
                }
            }

            projects.Sort(StringComparer.OrdinalIgnoreCase);
            return (new TransferContents(manifest.CreatedAt, manifest.AppVersion, master, projects), entries);
        }
    }

    /// <summary>A project file directly in <c>Projects/</c> with a valid file name; nothing that leaves the folder.</summary>
    private static bool IsProjectEntry(string entry)
    {
        if (!entry.StartsWith(ProjectsPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        string name = entry[ProjectsPrefix.Length..];
        return name.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
            && name.Length > ".json".Length
            && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0
            && name != ".." && !name.StartsWith('.');
    }

    private static T? Parse<T>(string name, byte[] bytes) => (T?)Parse(name, bytes, typeof(T));

    private static object? Parse(string name, byte[] bytes, Type type)
    {
        try
        {
            return JsonSerializer.Deserialize(bytes, type, JsonFile.Options);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"{name} ist keine gültige Datei: {ex.Message}", ex);
        }
    }

    private string LocalPath(string entry) => Path.Combine(_root, entry.Replace('/', Path.DirectorySeparatorChar));

    private static void WriteEntry(ZipArchive zip, string name, byte[] bytes)
    {
        using Stream stream = zip.CreateEntry(name, CompressionLevel.Optimal).Open();
        stream.Write(bytes);
    }

    private static void WriteAtomically(string path, byte[] bytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp = path + ".tmp";
        File.WriteAllBytes(temp, bytes);
        File.Move(temp, path, overwrite: true);
    }

    private sealed record MasterFile(string Entry, string Name, Type Type);
}
