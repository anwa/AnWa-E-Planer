using System.Text;

using AnWaEPlaner.Core.Catalog;
using AnWaEPlaner.Core.Planning;
using AnWaEPlaner.Core.Projects;

namespace AnWaEPlaner.Core.Tests;

public sealed class CombinationCheckerTests
{
    private static Combination Combination(string frame, params (string? Insert, string? Cover)[] fields) => new()
    {
        Location = "Tür",
        FrameArticleNumber = frame,
        Fields = [.. fields.Select(f => new Field { InsertArticleNumber = f.Insert, CoverArticleNumber = f.Cover })],
    };

    [Fact]
    public void Intermediate_switch_with_single_rocker_is_complete_but_unconfirmed()
    {
        using var catalog = new TestCatalog();

        CheckResult result = CombinationChecker.Check(Combination(TestCatalog.Frame1, (TestCatalog.Intermediate, TestCatalog.Rocker)), catalog.Store);

        Assert.Equal(CheckState.Warning, result.State);
        Assert.All(result.Issues, i => Assert.Equal(CheckState.Warning, i.State));
    }

    [Fact]
    public void Confirmed_compatibility_gives_ok()
    {
        using var catalog = new TestCatalog();
        Article rocker = catalog.Store.Find(TestCatalog.Rocker)!.Clone();
        rocker.CompatibilityConfirmed = true;
        Assert.True(catalog.Store.SaveOwn(rocker));

        CheckResult result = CombinationChecker.Check(Combination(TestCatalog.Frame1, (TestCatalog.TwoWay, TestCatalog.Rocker)), catalog.Store);

        Assert.Equal(CheckState.Ok, result.State);
    }

    [Fact]
    public void Socket_brings_its_cover_and_rejects_an_additional_one()
    {
        using var catalog = new TestCatalog();

        CheckResult without = CombinationChecker.Check(Combination(TestCatalog.Frame1, (TestCatalog.Socket, null)), catalog.Store);
        CheckResult with = CombinationChecker.Check(Combination(TestCatalog.Frame1, (TestCatalog.Socket, TestCatalog.Rocker)), catalog.Store);

        Assert.NotEqual(CheckState.Error, without.State);
        Assert.Equal(CheckState.Error, with.State);
        Assert.Contains(with.Issues, i => i.Field == 1 && i.Text.Contains("bringt die Abdeckung mit", StringComparison.Ordinal));
    }

    [Fact]
    public void Missing_or_unfitting_parts_are_errors_per_field()
    {
        using var catalog = new TestCatalog();

        CheckResult result = CombinationChecker.Check(
            Combination(TestCatalog.Frame4, (null, null), (TestCatalog.TwoWay, null), (TestCatalog.DoubleTwoWay, TestCatalog.Rocker), (TestCatalog.Intermediate, TestCatalog.RedRocker)),
            catalog.Store);

        Assert.Equal(CheckState.Error, result.State);
        Assert.Contains(result.Issues, i => i.Field == 1 && i.State == CheckState.Error && i.Text.Contains("kein Gerät", StringComparison.Ordinal));
        Assert.Contains(result.Issues, i => i.Field == 2 && i.State == CheckState.Error && i.Text.Contains("fehlt die Abdeckung", StringComparison.Ordinal));
        Assert.Contains(result.Issues, i => i.Field == 3 && i.State == CheckState.Error && i.Text.Contains("passt nicht", StringComparison.Ordinal));
        Assert.DoesNotContain(result.Issues, i => i.Field == 4 && i.State == CheckState.Error);
    }

    [Fact]
    public void Frame_must_exist_and_match_the_number_of_fields()
    {
        using var catalog = new TestCatalog();

        Assert.Contains(CombinationChecker.Check(new Combination(), catalog.Store).Issues, i => i.Text == "Kein Rahmen gewählt.");
        Assert.Contains(CombinationChecker.Check(Combination(TestCatalog.Frame2, (TestCatalog.Socket, null)), catalog.Store).Issues,
            i => i.State == CheckState.Error && i.Text.Contains("2 Felder", StringComparison.Ordinal));
    }

    [Fact]
    public void Compatible_covers_follow_the_catalog()
    {
        using var catalog = new TestCatalog();
        Article frame = catalog.Store.Find(TestCatalog.Frame1)!;

        Assert.Equal([TestCatalog.SeriesRocker],
            CombinationChecker.CompatibleCovers(catalog.Store.Find(TestCatalog.DoubleTwoWay), frame, catalog.Store.Articles).Select(a => a.ArticleNumber));
        Assert.Equal([TestCatalog.Rocker, TestCatalog.RedRocker],
            CombinationChecker.CompatibleCovers(catalog.Store.Find(TestCatalog.Intermediate), frame, catalog.Store.Articles).Select(a => a.ArticleNumber).Order());
        Assert.Empty(CombinationChecker.CompatibleCovers(catalog.Store.Find(TestCatalog.Socket), frame, catalog.Store.Articles));
    }

    [Fact]
    public void Visible_parts_of_another_design_line_do_not_fit_the_frame()
    {
        using var catalog = new TestCatalog();
        Article foreign = catalog.Store.Find(TestCatalog.Socket)!.Clone();
        foreign.ArticleNumber = "X-1";
        foreign.DesignLine = "andere Serie";
        Assert.True(catalog.Store.SaveOwn(foreign));

        CheckResult result = CombinationChecker.Check(Combination(TestCatalog.Frame1, ("X-1", null)), catalog.Store);

        Assert.Contains(result.Issues, i => i.State == CheckState.Error && i.Text.Contains("Serie des Rahmens", StringComparison.Ordinal));
        Assert.DoesNotContain(CombinationChecker.UsableInserts(catalog.Store.Find(TestCatalog.Frame1), catalog.Store.Articles), a => a.ArticleNumber == "X-1");
    }
}

public sealed class MaterialListTests
{
    private static Project Project() => new()
    {
        Rooms =
        [
            new Room
            {
                Name = "Flur",
                Combinations =
                [
                    new Combination
                    {
                        Location = "Tür; links",
                        FrameArticleNumber = TestCatalog.Frame2,
                        Fields =
                        [
                            new Field { InsertArticleNumber = TestCatalog.TwoWay, CoverArticleNumber = TestCatalog.Rocker },
                            new Field { InsertArticleNumber = TestCatalog.Socket },
                        ],
                    },
                ],
            },
            new Room
            {
                Name = "Küche",
                Combinations =
                [
                    new Combination { FrameArticleNumber = TestCatalog.Frame1, Fields = [new Field { InsertArticleNumber = TestCatalog.Socket }] },
                ],
            },
        ],
    };

    [Fact]
    public void Material_is_counted_over_all_rooms_and_the_stock_reduces_the_order()
    {
        using var catalog = new TestCatalog();
        Assert.True(catalog.Store.SetStock(TestCatalog.Socket, 1));

        MaterialList list = MaterialList.Build(Project(), catalog.Store);

        MaterialRow socket = Assert.Single(list.Rows, r => r.ArticleNumber == TestCatalog.Socket);
        Assert.Equal(2, socket.Quantity);
        Assert.Equal(1, socket.ToOrder);
        Assert.Equal(3.88m, socket.OrderTotal);
        Assert.Equal(6, list.Rows.Count);
        // 3.18 + 1.88 + 5.98 + 2.38 + 1 × 3.88 + one pack of 25 device boxes 7.18
        Assert.Equal(24.48m, list.OrderTotal);
        Assert.Equal(6, list.RoomRows.Count);
        Assert.Equal(ArticleKind.Frame, list.Rows[0].Article!.Kind);
    }

    [Fact]
    public void Csv_uses_semicolons_decimal_commas_and_quotes()
    {
        using var catalog = new TestCatalog();
        MaterialList list = MaterialList.Build(Project(), catalog.Store);

        string material = CsvExport.MaterialList(list);
        string rooms = CsvExport.RoomList(list);

        Assert.StartsWith("Art;Marke;Art.-Nr.;Bez.;Text;Menge;Einheit;Mein Bestand;Zu bestellen;Einzelpreis (€);", material, StringComparison.Ordinal);
        Assert.Contains("Einsatz;Busch-Jaeger;02.2CKA002011A6232;20 EUC-914;SCHUKO® Steckdosen-Einsatz mit Steckanschluss alpinweiß;2;Stk.;0;2;3,88;7,76;2026-11-30;", material, StringComparison.Ordinal);
        Assert.Contains("Flur;1;\"Tür; links\";Feld 1 Abdeckung;Busch-Jaeger;02.2CKA001731A2002;2506-914;", rooms, StringComparison.Ordinal);
        Assert.EndsWith("\r\n", material, StringComparison.Ordinal);
    }

    [Fact]
    public void Csv_file_starts_with_a_byte_order_mark()
    {
        string path = Path.Combine(Path.GetTempPath(), $"AnWaEPlaner-{Guid.NewGuid():N}.csv");
        try
        {
            CsvExport.Write(path, "Bez.;Text\r\n");

            byte[] bytes = File.ReadAllBytes(path);
            Assert.Equal(Encoding.UTF8.Preamble.ToArray(), bytes[..3]);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
