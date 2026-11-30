using AnWaEPlaner.Core.Projects;
using AnWaEPlaner.Core.Services;

using Microsoft.Extensions.Logging.Abstractions;

namespace AnWaEPlaner.Core.Tests;

public sealed class ProjectTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "AnWaEPlaner.Tests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private ProjectService CreateService() => new(NullLogger<ProjectService>.Instance, new FixedLocation(_folder));

    [Fact]
    public void Created_projects_get_unique_file_names_and_are_listed_newest_first()
    {
        ProjectService service = CreateService();

        string first = service.Create(new Project { Name = "Haus: Süd", Rooms = [new Room { Name = "Küche" }] });
        string second = service.Create(new Project { Name = "Haus: Süd" });

        Assert.Equal(Path.Combine(service.DirectoryPath, "Haus_ Süd.json"), first);
        Assert.Equal(Path.Combine(service.DirectoryPath, "Haus_ Süd (2).json"), second);
        IReadOnlyList<ProjectInfo> list = service.List();
        Assert.Equal([second, first], list.Select(p => p.Path));
        Assert.Equal(1, list[1].RoomCount);
    }

    [Fact]
    public void Saved_project_is_loaded_with_its_rooms_and_dates()
    {
        ProjectService service = CreateService();
        var project = new Project
        {
            Name = "Neubau",
            Address = "Musterweg 1",
            Rooms = [new Room { Name = "Flur", Combinations = [new Combination { Location = "Tür", FrameArticleNumber = "F1", Fields = [new Field { InsertArticleNumber = "I1" }] }] }],
        };
        string path = service.Create(project);

        Project loaded = service.Load(path);

        Assert.Equal("Musterweg 1", loaded.Address);
        Assert.NotNull(loaded.CreatedAt);
        Assert.NotNull(loaded.ModifiedAt);
        Assert.Equal("I1", loaded.Rooms[0].Combinations[0].Fields[0].InsertArticleNumber);
    }

    [Fact]
    public void Files_that_are_no_project_or_from_a_newer_version_are_not_opened_or_listed()
    {
        ProjectService service = CreateService();
        Directory.CreateDirectory(service.DirectoryPath);
        string broken = Path.Combine(service.DirectoryPath, "kaputt.json");
        string newer = Path.Combine(service.DirectoryPath, "neu.json");
        File.WriteAllText(broken, "{ nicht json");
        JsonFile.WriteAtomically(newer, new Project { Name = "Zukunft", SchemaVersion = Project.CurrentSchemaVersion + 1 });

        Assert.Contains("kaputt.json", Assert.Throws<IOException>(() => service.Load(broken)).Message, StringComparison.Ordinal);
        Assert.Contains("neueren Version", Assert.Throws<IOException>(() => service.Load(newer)).Message, StringComparison.Ordinal);
        Assert.Throws<IOException>(() => service.Load(Path.Combine(service.DirectoryPath, "fehlt.json")));
        Assert.Empty(service.List());
    }

    [Fact]
    public void Project_file_of_version_0_2_0_is_read()
    {
        ProjectService service = CreateService();
        Directory.CreateDirectory(service.DirectoryPath);
        string path = Path.Combine(service.DirectoryPath, "Projekt.json");
        File.WriteAllText(path, """
            { "SchemaVersion": 1, "Name": "Mein Haus", "Rooms": [ { "Name": "Flur", "Combinations": [ { "Location": "Tür", "FrameArticleNumber": "F1", "Fields": [ { "InsertArticleNumber": "I1", "CoverArticleNumber": null } ] } ] } ] }
            """);

        Project project = service.Load(path);

        Assert.Equal("Mein Haus", project.Name);
        Assert.Single(service.List());
    }

    [Fact]
    public void Recent_projects_keep_the_last_first_without_duplicates()
    {
        var settings = new AppSettings();
        for (int i = 1; i <= 7; i++)
        {
            settings.AddRecentProject($@"C:\p\{i}.json");
        }

        settings.AddRecentProject(@"C:\P\5.json");

        Assert.Equal(AppSettings.MaxRecentProjects, settings.RecentProjects.Count);
        Assert.Equal([@"C:\P\5.json", @"C:\p\7.json", @"C:\p\6.json", @"C:\p\4.json", @"C:\p\3.json"], settings.RecentProjects);
    }

    [Fact]
    public void File_names_replace_invalid_characters()
    {
        Assert.Equal("a_b_c", ProjectService.FileNameOf("a/b?c"));
        Assert.Equal("Projekt", ProjectService.FileNameOf("  ...  "));
    }

    [Fact]
    public void Combinations_are_moved_to_the_target_position()
    {
        var room = new Room { Combinations = [new() { Location = "A" }, new() { Location = "B" }, new() { Location = "C" }, new() { Location = "D" }] };

        Assert.True(room.MoveCombination(0, 2));
        Assert.Equal(["B", "C", "A", "D"], room.Combinations.Select(c => c.Location));

        Assert.True(room.MoveCombination(3, 0));
        Assert.Equal(["D", "B", "C", "A"], room.Combinations.Select(c => c.Location));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(-1, 0)]
    [InlineData(0, 3)]
    public void Invalid_moves_change_nothing(int from, int to)
    {
        var room = new Room { Combinations = [new() { Location = "A" }, new() { Location = "B" }, new() { Location = "C" }] };

        Assert.False(room.MoveCombination(from, to));
        Assert.Equal(["A", "B", "C"], room.Combinations.Select(c => c.Location));
    }

    [Fact]
    public void Order_of_the_combinations_is_saved()
    {
        ProjectService service = CreateService();
        var room = new Room { Name = "Küche", Combinations = [new() { Location = "A" }, new() { Location = "B" }] };
        room.MoveCombination(1, 0);

        string path = service.Create(new Project { Name = "Haus", Rooms = [room] });

        Assert.Equal(["B", "A"], service.Load(path).Rooms[0].Combinations.Select(c => c.Location));
    }

    private sealed class FixedLocation(string path) : IUserDataLocation
    {
        public string DirectoryPath { get; } = path;
    }
}
