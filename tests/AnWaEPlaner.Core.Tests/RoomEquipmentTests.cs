using AnWaEPlaner.Core.Catalog;
using AnWaEPlaner.Core.Planning;
using AnWaEPlaner.Core.Projects;
using AnWaEPlaner.Core.Services;

using Microsoft.Extensions.Logging.Abstractions;

namespace AnWaEPlaner.Core.Tests;

public sealed class RoomEquipmentTests
{
    private const string Net1 = "EW.NET1U";
    private const string Net2 = "EW.NET2U";
    private const string DataCover1 = "02.2CKA001753A0225";
    private const string DataCover2 = "02.2CKA001753A0226";

    [Fact]
    public void Lan_articles_are_shipped_with_their_covers()
    {
        using var catalog = new TestCatalog();

        Assert.Empty(catalog.Store.Issues);
        Article net2 = catalog.Store.Find(Net2)!;
        Assert.Equal(DeviceFunction.Data, net2.Function);
        Assert.Equal(2, net2.Outlets);
        Assert.Equal(11.98m, net2.PriceEur);
        Assert.Equal([DataCover2], CombinationChecker.CompatibleCovers(net2, catalog.Store.Find(TestCatalog.Frame1), catalog.Store.Articles).Select(a => a.ArticleNumber));
        Assert.Equal([DataCover1], CombinationChecker.CompatibleCovers(catalog.Store.Find(Net1), catalog.Store.Find(TestCatalog.Frame1), catalog.Store.Articles).Select(a => a.ArticleNumber));
        Assert.Equal(DeviceFunction.Socket, catalog.Store.Find(TestCatalog.Socket)!.Function);
        Assert.Equal(DeviceFunction.Switch, catalog.Store.Find(TestCatalog.Intermediate)!.Function);
    }

    [Fact]
    public void Schema_1_project_gets_the_default_floor()
    {
        var project = new Project { SchemaVersion = 1, Floors = null!, Rooms = [new Room { Name = "Flur", Floor = null!, Equipment = null!, Combinations = null! }] };

        project.Normalize();

        Assert.Equal([Project.DefaultFloor], project.Floors);
        Assert.Equal(Project.DefaultFloor, project.Rooms[0].Floor);
        Assert.Empty(project.Rooms[0].Equipment);
        Assert.Equal(Project.CurrentSchemaVersion, project.SchemaVersion);
    }

    [Fact]
    public void Room_on_an_unknown_floor_adds_the_floor()
    {
        var project = new Project { Floors = ["Keller"], Rooms = [new Room { Name = "Bad", Floor = "Dachgeschoss" }] };

        project.Normalize();

        Assert.Equal(["Keller", "Dachgeschoss"], project.Floors);
    }

    [Fact]
    public void Equipment_and_device_boxes_are_in_the_material_list_and_rooms_follow_the_floor_order()
    {
        using var catalog = new TestCatalog();
        var project = new Project
        {
            Floors = ["Keller", "Erdgeschoss"],
            Rooms =
            [
                new Room
                {
                    Name = "Wohnen", Floor = "Erdgeschoss",
                    Combinations = [new Combination { FrameArticleNumber = TestCatalog.Frame2, Fields = [new Field { InsertArticleNumber = TestCatalog.Socket }, new Field { InsertArticleNumber = TestCatalog.Socket }] }],
                    Equipment = [new EquipmentItem { Kind = EquipmentKind.LightOutlet, Description = "Decke", Quantity = 2 }, new EquipmentItem { Kind = EquipmentKind.Cable, Description = "NYM-J 3×1,5", Quantity = 12.5m }],
                },
                new Room
                {
                    Name = "Hobby", Floor = "Keller",
                    Combinations = [new Combination { FrameArticleNumber = TestCatalog.Frame1, Fields = [new Field { InsertArticleNumber = TestCatalog.Socket }] }],
                    Equipment = [new EquipmentItem { Kind = EquipmentKind.Cable, Description = "NYM-J 3×1,5", Quantity = 7.5m }],
                },
            ],
        };

        MaterialList list = MaterialList.Build(project, catalog.Store);

        MaterialRow boxes = list.Rows.Single(r => r.Article?.Kind == ArticleKind.Box);
        Assert.Equal((1, "3 Stk. benötigt (3 Gerätedosen, 1 je Feld, + 0 UP-Dosen)"), (boxes.Quantity, boxes.Note));
        Assert.Equal(new EquipmentRow("Leuchtenauslass", "Decke", 2, "Stk."), Assert.Single(list.Equipment));
        Assert.Equal(1, list.Rows.Single(r => r.ArticleNumber == "00318").Quantity);
        Assert.Equal("Keller", list.RoomRows[0].Floor);

        string material = CsvExport.MaterialList(list);
        string rooms = CsvExport.RoomList(list);
        Assert.Contains(";00318;NYM-J 3x1,5;Mantelleitung PVC grau NYM-J 3x1,5 mm² 50 Meter;1;Stk.;0;1;47,88;47,88;2026-11-30;", material, StringComparison.Ordinal);
        Assert.Contains("20 m benötigt", material, StringComparison.Ordinal);
        Assert.StartsWith("Geschoss;Raum;Kombination;", rooms, StringComparison.Ordinal);
        Assert.Contains("Erdgeschoss;Wohnen;;;Kabel;;;;NYM-J 3×1,5;12,5;m", rooms, StringComparison.Ordinal);
    }
}

public sealed class MinimumEquipmentTests
{
    private static MinimumEquipmentTable Table(bool confirmed = true) => new()
    {
        Source = "Test",
        Confirmed = confirmed,
        Rows =
        [
            new MinimumRow { RoomType = "Wohnen", UpToAreaM2 = 12, Sockets = 2, LightOutlets = 1 },
            new MinimumRow { RoomType = "Wohnen", Sockets = 4, LightOutlets = 2, Data = 1 },
            new MinimumRow { RoomType = "Flur" },
        ],
    };

    private static Room Room(double? area, string? type = "Wohnen") => new()
    {
        Name = "Wohnen",
        RoomType = type,
        AreaM2 = area,
        Combinations =
        [
            new Combination
            {
                FrameArticleNumber = TestCatalog.Frame2,
                Fields = [new Field { InsertArticleNumber = TestCatalog.Socket }, new Field { InsertArticleNumber = "EW.NET2U" }],
            },
            new Combination { FrameArticleNumber = TestCatalog.Frame1, Fields = [new Field { InsertArticleNumber = TestCatalog.Socket }] },
        ],
        Equipment = [new EquipmentItem { Kind = EquipmentKind.LightOutlet, Quantity = 1 }],
    };

    [Fact]
    public void Small_room_uses_the_first_band_and_is_fulfilled()
    {
        using var catalog = new TestCatalog();

        RoomRequirementResult result = RoomRequirementCheck.Check(Room(10), Table(), catalog.Store);

        Assert.Equal(RequirementState.Ok, result.State);
        Assert.Null(result.Note);
        RequirementLine sockets = result.Lines.Single(l => l.Label == "Steckdosen");
        Assert.Equal((2, 2m), (sockets.Required, sockets.Planned));
        // The double data outlet counts twice; the small room has no data requirement.
        RequirementLine data = result.Lines.Single(l => l.Label == "Datenanschlüsse");
        Assert.Equal((null, 2m, RequirementState.NotSet), (data.Required, data.Planned, data.State));
    }

    [Fact]
    public void Larger_room_uses_the_open_band_and_misses_values()
    {
        using var catalog = new TestCatalog();

        RoomRequirementResult result = RoomRequirementCheck.Check(Room(18), Table(), catalog.Store);

        Assert.Equal(RequirementState.Warning, result.State);
        Assert.Equal(RequirementState.Warning, result.Lines.Single(l => l.Label == "Steckdosen").State);
        Assert.Equal(RequirementState.Ok, result.Lines.Single(l => l.Label == "Datenanschlüsse").State);
    }

    [Fact]
    public void Missing_area_type_or_values_are_not_judged()
    {
        using var catalog = new TestCatalog();

        Assert.Contains("Fläche", RoomRequirementCheck.Check(Room(null), Table(), catalog.Store).Note, StringComparison.Ordinal);
        Assert.Equal("Keine Raumart gewählt.", RoomRequirementCheck.Check(Room(10, null), Table(), catalog.Store).Note);
        Assert.Contains("nicht in der Tabelle", RoomRequirementCheck.Check(Room(10, "Garage"), Table(), catalog.Store).Note, StringComparison.Ordinal);
        RoomRequirementResult hall = RoomRequirementCheck.Check(Room(null, "Flur"), Table(), catalog.Store);
        Assert.Equal(RequirementState.NotSet, hall.State);
        Assert.Equal("Die Werte der Tabelle sind nicht bestätigt.", RoomRequirementCheck.Check(Room(10), Table(confirmed: false), catalog.Store).Note);
    }

    [Fact]
    public void Table_rejects_overlapping_rows_and_negative_values()
    {
        MinimumEquipmentTable table = Table();
        table.Rows.Add(new MinimumRow { RoomType = "Wohnen", Sockets = -1 });

        IReadOnlyList<string> problems = table.Validate();

        Assert.Contains(problems, p => p.Contains("dieselbe Fläche", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains("negativ", StringComparison.Ordinal));
    }

    [Fact]
    public void Shipped_table_has_the_values_of_the_source_unconfirmed_and_the_users_copy_replaces_it()
    {
        string folder = Path.Combine(Path.GetTempPath(), "AnWaEPlaner.Tests", Guid.NewGuid().ToString("N"));
        try
        {
            var store = new MinimumEquipmentStore(NullLogger<MinimumEquipmentStore>.Instance, new FixedLocation(folder));
            store.Load();

            Assert.False(store.IsOwn);
            Assert.False(store.Table.Confirmed);
            Assert.Contains("DIN 18015-2:2021-10", store.Table.Source, StringComparison.Ordinal);
            Assert.Contains("elektrofachkraft.de", store.Table.Source, StringComparison.Ordinal);
            MinimumRow kitchen = store.Table.Rows.Single(r => r.RoomType == "Küche");
            Assert.Equal((4, 2), (kitchen.Sockets!.Value, kitchen.LightOutlets!.Value));
            Assert.Equal([7, 10], store.Table.Rows.Where(r => r.RoomType == "Wohnzimmer").OrderBy(r => r.UpToAreaM2 ?? double.MaxValue).Select(r => r.Sockets!.Value));
            Assert.Equal([8, 10], store.Table.Rows.Where(r => r.RoomType == "Schlaf-/Kinder-/Gästezimmer").OrderBy(r => r.UpToAreaM2 ?? double.MaxValue).Select(r => r.Sockets!.Value));
            // Room types the source does not show stay without values; no row has data, TV or telephone values.
            MinimumRow hall = store.Table.Rows.Single(r => r.RoomType == "Flur");
            Assert.True(hall.Sockets is null && hall.LightOutlets is null);
            Assert.All(store.Table.Rows, r => Assert.True(r.Data is null && r.Tv is null && r.Telephone is null));
            Assert.Empty(store.Table.Validate());

            Assert.True(store.Save(Table()));
            var reloaded = new MinimumEquipmentStore(NullLogger<MinimumEquipmentStore>.Instance, new FixedLocation(folder));
            reloaded.Load();
            Assert.True(reloaded.IsOwn);
            Assert.Equal(4, reloaded.Table.Rows[1].Sockets);
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    private sealed class FixedLocation(string path) : IUserDataLocation
    {
        public string DirectoryPath { get; } = path;
    }
}
