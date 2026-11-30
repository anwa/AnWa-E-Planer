using System.IO.Compression;
using System.Text;

using AnWaEPlaner.Core.Services;

using Microsoft.Extensions.Logging.Abstractions;

namespace AnWaEPlaner.Core.Tests;

public sealed class DataTransferTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "AnWaEPlaner.Tests", Guid.NewGuid().ToString("N"));

    private string Source => Path.Combine(_folder, "source");

    private string Target => Path.Combine(_folder, "target");

    private string Archive => Path.Combine(_folder, "export.zip");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static DataTransfer Transfer(string root) => new(new FixedLocation(root), NullLogger<DataTransfer>.Instance);

    private static void Put(string root, string relative, string text)
    {
        string path = Path.Combine(root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private static string Text(string root, string relative) => File.ReadAllText(Path.Combine(root, relative));

    private void FillSource()
    {
        Put(Source, @"Catalog\own-articles.json", """{ "Articles": [ { "ArticleNumber": "X1", "Kind": "Frame", "Brand": "B", "Type": "T" } ] }""");
        Put(Source, @"Catalog\inventory.json", """{ "X1": 3 }""");
        Put(Source, "minimum-equipment.json", """{ "Source": "Quelle" }""");
        Put(Source, @"Projects\Haus.json", """{ "SchemaVersion": 3, "Name": "Haus" }""");
        Put(Source, "settings.json", """{ "Theme": "Dark" }""");
    }

    [Fact]
    public void Export_holds_master_data_and_projects_but_not_the_settings()
    {
        FillSource();

        TransferContents contents = Transfer(Source).Export(Archive, includeProjects: true);

        Assert.Equal(["Eigene Artikel der Gerätedatenbank", "Mein Bestand", "Mindestausstattung (DIN 18015-2)"], contents.MasterData);
        Assert.Equal(["Haus.json"], contents.Projects);
        using ZipArchive zip = ZipFile.OpenRead(Archive);
        Assert.DoesNotContain(zip.Entries, e => e.FullName.Contains("settings", StringComparison.Ordinal));
        Assert.Contains(zip.Entries, e => e.FullName == "Projects/Haus.json");
    }

    [Fact]
    public void Export_without_projects_leaves_them_out()
    {
        FillSource();

        TransferContents contents = Transfer(Source).Export(Archive, includeProjects: false);

        Assert.Empty(contents.Projects);
        Assert.Empty(Transfer(Source).Read(Archive).Projects);
    }

    [Fact]
    public void Import_replaces_master_data_adds_projects_and_keeps_a_backup()
    {
        FillSource();
        Transfer(Source).Export(Archive, includeProjects: true);
        Put(Target, @"Catalog\inventory.json", """{ "OLD": 1 }""");
        Put(Target, "cables.json", """{ "Source": "alt" }""");
        Put(Target, @"Projects\Haus.json", """{ "SchemaVersion": 3, "Name": "Alt" }""");
        Put(Target, @"Projects\Garage.json", """{ "SchemaVersion": 3, "Name": "Garage" }""");
        DataTransfer target = Transfer(Target);

        Assert.Equal(["Haus.json"], target.ExistingProjects(target.Read(Archive)));
        ImportResult result = target.Import(Archive, includeProjects: true);

        Assert.Equal(Text(Source, @"Catalog\inventory.json"), Text(Target, @"Catalog\inventory.json"));
        Assert.Equal(Text(Source, @"Catalog\own-articles.json"), Text(Target, @"Catalog\own-articles.json"));
        Assert.False(File.Exists(Path.Combine(Target, "cables.json")), "A table the archive does not hold falls back to the shipped one.");
        Assert.Contains("\"Haus\"", Text(Target, @"Projects\Haus.json"), StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(Target, @"Projects\Garage.json")));
        Assert.Equal(1, result.ProjectCount);

        // The backup holds the data as they were before the import.
        TransferContents backup = Transfer(_folder).Read(result.BackupPath);
        Assert.Equal(["Garage.json", "Haus.json"], backup.Projects);
        using ZipArchive zip = ZipFile.OpenRead(result.BackupPath);
        using var reader = new StreamReader(zip.GetEntry("cables.json")!.Open(), Encoding.UTF8);
        Assert.Contains("alt", reader.ReadToEnd(), StringComparison.Ordinal);
    }

    [Fact]
    public void Import_without_projects_leaves_the_projects_alone()
    {
        FillSource();
        Transfer(Source).Export(Archive, includeProjects: true);
        Put(Target, @"Projects\Haus.json", """{ "SchemaVersion": 3, "Name": "Alt" }""");

        ImportResult result = Transfer(Target).Import(Archive, includeProjects: false);

        Assert.Equal(0, result.ProjectCount);
        Assert.Contains("\"Alt\"", Text(Target, @"Projects\Haus.json"), StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(Target, @"Catalog\own-articles.json")));
    }

    [Theory]
    [InlineData("../evil.json")]
    [InlineData("Projects/../../evil.json")]
    [InlineData("Projects/sub/Haus.json")]
    [InlineData("settings.json")]
    public void Unknown_or_escaping_entries_are_rejected(string entry)
    {
        WriteArchive(("manifest.json", """{ "Format": "AnWa-E-Planer-Daten", "FormatVersion": 1 }"""), (entry, "{}"));

        Assert.Throws<InvalidDataException>(() => Transfer(Target).Import(Archive, includeProjects: true));
        Assert.False(Directory.Exists(Target), "Nothing is written when the archive is rejected.");
    }

    [Fact]
    public void Archive_without_manifest_is_rejected()
    {
        WriteArchive(("cables.json", "{}"));

        InvalidDataException ex = Assert.Throws<InvalidDataException>(() => Transfer(Target).Read(Archive));
        Assert.Contains("manifest.json", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Invalid_json_is_rejected_before_anything_is_written()
    {
        Put(Target, "cables.json", """{ "Source": "alt" }""");
        WriteArchive(("manifest.json", """{ "Format": "AnWa-E-Planer-Daten", "FormatVersion": 1 }"""), ("cables.json", "{ kaputt"));

        Assert.Throws<InvalidDataException>(() => Transfer(Target).Import(Archive, includeProjects: true));
        Assert.Contains("alt", Text(Target, "cables.json"), StringComparison.Ordinal);
        Assert.False(Directory.Exists(Path.Combine(Target, DataTransfer.BackupFolderName)));
    }

    [Fact]
    public void Archive_of_a_newer_format_is_rejected()
    {
        WriteArchive(("manifest.json", """{ "Format": "AnWa-E-Planer-Daten", "FormatVersion": 99, "AppVersion": "9.0.0" }"""));

        InvalidDataException ex = Assert.Throws<InvalidDataException>(() => Transfer(Target).Read(Archive));
        Assert.Contains("9.0.0", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Other_files_are_not_archives()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Archive, "kein zip");

        Assert.Throws<InvalidDataException>(() => Transfer(Target).Read(Archive));
    }

    private void WriteArchive(params (string Name, string Text)[] entries)
    {
        Directory.CreateDirectory(_folder);
        using ZipArchive zip = ZipFile.Open(Archive, ZipArchiveMode.Create);
        foreach ((string name, string text) in entries)
        {
            using var writer = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false));
            writer.Write(text);
        }
    }

    private sealed class FixedLocation(string path) : IUserDataLocation
    {
        public string DirectoryPath { get; } = path;
    }
}
