using AnWaEPlaner.Core.Catalog;
using AnWaEPlaner.Core.Planning;
using AnWaEPlaner.Core.Projects;
using AnWaEPlaner.Core.Services;

using Microsoft.Extensions.Logging.Abstractions;

namespace AnWaEPlaner.Core.Tests;

public sealed class BoardTests
{
    private const string Vu36 = "04.VU36NC";
    private const string Vu24 = "04.VU24NC";
    private const string Rcd4 = "04.CDA440D";
    private const string Rcd2 = "04.CDA225D";
    private const string B16 = "04.MBN116";
    private const string B20 = "04.MBN120";
    private const string B16ThreePole = "04.MBN316";

    private static CableTable Cables(bool confirmed = true) => new()
    {
        Confirmed = confirmed,
        Rows = [new CableRow { CableType = "NYM-J 3×1,5", MaxBreakerA = 16 }, new CableRow { CableType = "NYM-J 5×2,5" }],
    };

    private static Project Project(params Circuit[] circuits) => new()
    {
        Board = new Board
        {
            EnclosureArticleNumber = Vu36,
            Rcds = [new RcdSlot { Id = "fi1", Name = "FI 1", ArticleNumber = Rcd4 }, new RcdSlot { Id = "fi2", Name = "FI 2", ArticleNumber = Rcd2 }],
            Circuits = [.. circuits],
        },
    };

    private static Circuit Circuit(string name, string? rcd, string? breaker, string? cable = "NYM-J 3×1,5", decimal? length = 12)
        => new() { Id = name, Name = name, RcdId = rcd, BreakerArticleNumber = breaker, CableType = cable, CableLengthM = length };

    [Fact]
    public void Hager_articles_are_shipped_with_their_technical_values()
    {
        using var catalog = new TestCatalog();

        Assert.Empty(catalog.Store.Issues);
        Assert.Equal(36, catalog.Store.Find(Vu36)!.Modules);
        Article rcd = catalog.Store.Find(Rcd4)!;
        Assert.Equal((ArticleKind.Rcd, 4, 4, 40m, 30, "A", 38.48m), (rcd.Kind, rcd.Poles, rcd.ModuleWidth, rcd.RatedCurrentA, rcd.ResidualCurrentMa, rcd.RcdType, rcd.PriceEur));
        Article mcb = catalog.Store.Find(B16)!;
        Assert.Equal((ArticleKind.Mcb, 1, 1, 16m, "B"), (mcb.Kind, mcb.Poles, mcb.ModuleWidth, mcb.RatedCurrentA, mcb.Characteristic));
        Assert.Equal(3, catalog.Store.Find(B16ThreePole)!.ModuleWidth);
        Assert.All(catalog.Store.Articles.Where(a => a.Brand == "Hager"), a => Assert.NotNull(a.PriceEur));
    }

    [Fact]
    public void Complete_board_has_no_findings_and_counts_its_modules()
    {
        using var catalog = new TestCatalog();

        BoardResult result = BoardChecker.Check(Project(Circuit("Küche", "fi1", B16), Circuit("Bad", "fi2", B16)), catalog.Store, Cables());

        Assert.Equal(CheckState.Ok, result.State);
        Assert.Equal(4 + 2 + 1 + 1, result.UsedModules);
        Assert.Equal(36, result.AvailableModules);
    }

    [Fact]
    public void Breaker_above_the_cable_limit_is_an_error()
    {
        using var catalog = new TestCatalog();

        BoardResult result = BoardChecker.Check(Project(Circuit("Küche", "fi1", B20)), catalog.Store, Cables());

        BoardIssue issue = Assert.Single(result.Issues);
        Assert.Equal((CheckState.Error, "Küche"), (issue.State, issue.CircuitId));
        Assert.Contains("20 A", issue.Text, StringComparison.Ordinal);
        Assert.Contains("16 A", issue.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Three_pole_breaker_behind_a_two_pole_rcd_is_an_error()
    {
        using var catalog = new TestCatalog();

        BoardResult result = BoardChecker.Check(Project(Circuit("Herd", "fi2", B16ThreePole, "NYM-J 5×2,5")), catalog.Store, Cables());

        Assert.Contains(result.Issues, i => i.State == CheckState.Error && i.Text.Contains("4-poligen FI", StringComparison.Ordinal));
        // The cable has no value in the table: not judged, but named.
        Assert.Contains(result.Issues, i => i.State == CheckState.Warning && i.Text.Contains("kein höchster LS-Nennstrom", StringComparison.Ordinal));
    }

    [Fact]
    public void Missing_parts_are_named()
    {
        using var catalog = new TestCatalog();

        BoardResult result = BoardChecker.Check(Project(Circuit("Licht", null, null, null, null)), catalog.Store, Cables(confirmed: false));

        Assert.Contains(result.Issues, i => i.State == CheckState.Error && i.Text == "Licht: kein LS-Schalter gewählt.");
        Assert.Contains(result.Issues, i => i.State == CheckState.Warning && i.Text == "Licht: keinem FI zugeordnet.");
        Assert.Contains(result.Issues, i => i.State == CheckState.Warning && i.Text == "Licht: kein Kabel gewählt.");
        Assert.Contains(result.Issues, i => i.Text == "Die Kabeltabelle ist nicht bestätigt.");
    }

    [Fact]
    public void Too_many_devices_for_the_enclosure_is_an_error()
    {
        using var catalog = new TestCatalog();
        Project project = Project([.. Enumerable.Range(1, 20).Select(i => Circuit($"K{i}", "fi1", B16))]);
        project.Board.EnclosureArticleNumber = Vu24;

        BoardResult result = BoardChecker.Check(project, catalog.Store, Cables());

        Assert.Equal(26, result.UsedModules);
        Assert.Contains(result.Issues, i => i.State == CheckState.Error && i.Text.Contains("26 TE", StringComparison.Ordinal) && i.Text.Contains("24 TE", StringComparison.Ordinal));
    }

    [Fact]
    public void Board_parts_and_circuit_cables_are_in_the_material_list()
    {
        using var catalog = new TestCatalog();
        Project project = Project(Circuit("Küche", "fi1", B16, length: 18.5m), Circuit("Bad", "fi1", B16, length: 9.5m));

        MaterialList list = MaterialList.Build(project, catalog.Store);

        Assert.Equal(2, list.Rows.Single(r => r.ArticleNumber == B16).Quantity);
        Assert.Equal(1, list.Rows.Single(r => r.ArticleNumber == Vu36).Quantity);
        // 28 m NYM-J 3×1,5: one 50 m ring is the cheapest whole-ring choice.
        MaterialRow cable = list.Rows.Single(r => r.ArticleNumber == "00318");
        Assert.Equal((1, "28 m benötigt"), (cable.Quantity, cable.Note));
        Assert.DoesNotContain(list.Equipment, e => e.KindText == "Kabel");
        Assert.Contains(list.RoomRows, r => r.Room == MaterialList.BoardRoom && r.Part == "FI-Schutzschalter" && r.Location == "FI 1");
    }

    [Fact]
    public void Project_of_schema_2_gets_an_empty_board()
    {
        var project = new Project { SchemaVersion = 2, Board = null! };

        project.Normalize();

        Assert.NotNull(project.Board);
        Assert.Empty(project.Board.Circuits);
        Assert.Equal(Projects.Project.CurrentSchemaVersion, project.SchemaVersion);
    }

    [Fact]
    public void Shipped_cable_table_has_types_without_values()
    {
        string folder = Path.Combine(Path.GetTempPath(), "AnWaEPlaner.Tests", Guid.NewGuid().ToString("N"));
        try
        {
            var store = new CableTableStore(NullLogger<CableTableStore>.Instance, new FixedLocation(folder));
            store.Load();

            Assert.Contains("NYM-J 3×1,5", store.Table.CableTypes);
            Assert.All(store.Table.Rows, r => Assert.Null(r.MaxBreakerA));
            Assert.False(store.Table.Confirmed);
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
