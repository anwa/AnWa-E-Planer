using AnWaEPlaner.Core.Catalog;
using AnWaEPlaner.Core.Planning;
using AnWaEPlaner.Core.Projects;
using AnWaEPlaner.Core.Services;

using Microsoft.Extensions.Logging.Abstractions;

namespace AnWaEPlaner.Core.Tests;

public sealed class BoxCableTests
{
    private static Project WithCable(string type, decimal metres, decimal flushBoxes = 0) => new()
    {
        Rooms =
        [
            new Room
            {
                Name = "Raum",
                Equipment =
                [
                    new EquipmentItem { Kind = EquipmentKind.Cable, Description = type, Quantity = metres },
                    new EquipmentItem { Kind = EquipmentKind.FlushBox, Description = "Abzweig", Quantity = flushBoxes },
                ],
            },
        ],
    };

    [Fact]
    public void Shipped_boxes_and_cables_have_package_size_price_and_cable_type()
    {
        using var catalog = new TestCatalog();

        Article box = Assert.Single(catalog.Store.Articles, a => a.Kind == ArticleKind.Box);
        Assert.Equal(("1555-05", 25m, 7.18m), (box.Type, box.PackageQuantity!.Value, box.PriceEur!.Value));
        List<Article> cables = [.. catalog.Store.Articles.Where(a => a.Kind == ArticleKind.Cable)];
        Assert.Equal(14, cables.Count);
        Assert.All(cables, c => Assert.True(c.CableType is not null && c.PackageQuantity > 0 && c.PriceEur > 0));
    }

    [Theory]
    [InlineData("NYM-J 3×1,5", 40, "00318", 1)]   // one 50 m ring 47.88 €
    [InlineData("NYM-J 3x1,5", 60, "00317", 1)]   // one 100 m ring 94.88 € is cheaper than two 50 m rings 95.76 €
    [InlineData("NYM-J 3 x 1,5 mm²", 160, "00317", 2)]
    [InlineData("NYM-J 5×4,0", 12, "00343", 12)]  // by the metre 12 × 5.38 € instead of a 50 m ring 203.08 €
    [InlineData("NYM-J 5x4", 45, "00342", 1)]     // a 50 m ring 203.08 € instead of 45 × 5.38 € = 242.10 €
    public void Cable_metres_become_the_cheapest_whole_rings(string type, int metres, string expected, int quantity)
    {
        using var catalog = new TestCatalog();

        MaterialList list = MaterialList.Build(WithCable(type, metres), catalog.Store);

        MaterialRow row = Assert.Single(list.Rows, r => r.Article?.Kind == ArticleKind.Cable);
        Assert.Equal((expected, quantity), (row.ArticleNumber, row.Quantity));
        Assert.Equal($"{metres} m benötigt", row.Note);
    }

    [Fact]
    public void Cable_without_catalog_article_stays_without_article()
    {
        using var catalog = new TestCatalog();

        MaterialList list = MaterialList.Build(WithCable("NYY-J 3×1,5", 30), catalog.Store);

        Assert.DoesNotContain(list.Rows, r => r.Article?.Kind == ArticleKind.Cable);
        Assert.Contains(new EquipmentRow("Kabel", "NYY-J 3×1,5", 30m, "m"), list.Equipment);
    }

    [Fact]
    public void Device_boxes_and_extra_boxes_become_whole_packs_of_the_chosen_box()
    {
        using var catalog = new TestCatalog();
        Article other = catalog.Store.Find("12.1555-05")!.Clone();
        other.ArticleNumber = "OWN-BOX";
        other.PackageQuantity = 10;
        Assert.True(catalog.Store.SaveOwn(other));
        Project project = WithCable("NYM-J 3×1,5", 0, flushBoxes: 24);
        project.Rooms[0].Combinations = [new Combination { FrameArticleNumber = TestCatalog.Frame2, Fields = [new Field(), new Field()] }];

        MaterialList standard = MaterialList.Build(project, catalog.Store);
        project.DeviceBoxArticleNumber = "OWN-BOX";
        MaterialList chosen = MaterialList.Build(project, catalog.Store);

        Assert.Equal(("12.1555-05", 2), (standard.Rows.Single(r => r.Article?.Kind == ArticleKind.Box).ArticleNumber, standard.Rows.Single(r => r.Article?.Kind == ArticleKind.Box).Quantity));
        Assert.Equal(("OWN-BOX", 3), (chosen.Rows.Single(r => r.Article?.Kind == ArticleKind.Box).ArticleNumber, chosen.Rows.Single(r => r.Article?.Kind == ArticleKind.Box).Quantity));
        Assert.Contains("26 Stk. benötigt (2 Gerätedosen, 1 je Feld, + 24 UP-Dosen)", chosen.Rows.Single(r => r.Article?.Kind == ArticleKind.Box).Note, StringComparison.Ordinal);
        Assert.DoesNotContain(chosen.Equipment, e => e.KindText == "UP-Dose");
    }

    [Fact]
    public void Cable_keys_ignore_spelling_differences()
    {
        Assert.Equal(MaterialList.CableKey("NYM-J 3×1,5"), MaterialList.CableKey("nym-j 3 x 1,5 mm²"));
        Assert.Equal(MaterialList.CableKey("NYM-J 5×4"), MaterialList.CableKey("NYM-J 5x4,0mm2"));
        Assert.NotEqual(MaterialList.CableKey("NYM-J 5×1,5"), MaterialList.CableKey("NYM-J 3×1,5"));
    }

    [Fact]
    public void Shipped_din_values_check_a_large_living_room()
    {
        using var catalog = new TestCatalog();
        var store = new MinimumEquipmentStore(NullLogger<MinimumEquipmentStore>.Instance, new FixedLocation(Path.Combine(Path.GetTempPath(), "AnWaEPlaner.Tests", Guid.NewGuid().ToString("N"))));
        store.Load();
        var room = new Room
        {
            Name = "Wohnen",
            RoomType = "Wohnzimmer",
            AreaM2 = 24,
            Equipment = [new EquipmentItem { Kind = EquipmentKind.LightOutlet, Quantity = 2 }],
        };

        RoomRequirementResult result = RoomRequirementCheck.Check(room, store.Table, catalog.Store);

        Assert.Equal(10, result.Lines.Single(l => l.Label == "Steckdosen").Required);
        Assert.Equal(RequirementState.Ok, result.Lines.Single(l => l.Label == "Leuchtenauslässe").State);
        Assert.Equal(RequirementState.Warning, result.State);
        Assert.Equal("Die Werte der Tabelle sind nicht bestätigt.", result.Note);
    }

    private sealed class FixedLocation(string path) : IUserDataLocation
    {
        public string DirectoryPath { get; } = path;
    }
}
