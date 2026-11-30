using AnWaEPlaner.Core.Catalog;
using AnWaEPlaner.Core.Planning;
using AnWaEPlaner.Core.Projects;

namespace AnWaEPlaner.Core.Tests;

public sealed class OrderListTests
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
                        FrameArticleNumber = TestCatalog.Frame2,
                        Fields = [new Field { InsertArticleNumber = TestCatalog.TwoWay, CoverArticleNumber = TestCatalog.Rocker }, new Field { InsertArticleNumber = TestCatalog.Socket }],
                    },
                    new Combination { FrameArticleNumber = TestCatalog.Frame1, Fields = [new Field { InsertArticleNumber = "OWN-1" }, new Field { InsertArticleNumber = "GONE" }] },
                ],
                Equipment = [new EquipmentItem { Kind = EquipmentKind.Cable, Description = "NYM-J 3×1,5", Quantity = 20 }],
            },
        ],
    };

    [Fact]
    public void Shipped_articles_name_their_supplier()
    {
        using var catalog = new TestCatalog();

        Assert.All(catalog.Store.Articles, a => Assert.Equal("Elektro-Wandelt", a.Supplier));
    }

    [Fact]
    public void Articles_are_grouped_by_supplier_without_stock_and_unknown_articles()
    {
        using var catalog = new TestCatalog();
        Assert.True(catalog.Store.SetStock(TestCatalog.Rocker, 5));
        Assert.True(catalog.Store.SaveOwn(new Article { ArticleNumber = "OWN-1", Type = "X", Name = "Eigener Einsatz", Kind = ArticleKind.Insert, IncludesCover = true }));

        OrderList orders = OrderList.Build(MaterialList.Build(Project(), catalog.Store));

        Assert.Equal(["Elektro-Wandelt", OrderList.NoSupplier], orders.Suppliers.Select(s => s.Supplier));
        SupplierOrder shop = orders.Suppliers[0];
        Assert.DoesNotContain(shop.Lines, l => l.ArticleNumber == TestCatalog.Rocker);
        Assert.Equal(1, shop.Lines.Single(l => l.ArticleNumber == TestCatalog.Socket).Quantity);
        // 3.18 + 1.88 + 5.98 + 3.88 + box pack 7.18 + 50 m ring NYM-J 3×1,5 47.88
        Assert.Equal(69.98m, shop.Total);
        Assert.Equal(1, orders.Suppliers[1].MissingPrices);
        Assert.Equal("GONE", Assert.Single(orders.NotInCatalog).ArticleNumber);
        Assert.Empty(orders.ToProcure);
        Assert.Equal("20 m benötigt", shop.Lines.Single(l => l.ArticleNumber == "00318").Note);
        Assert.Equal(69.98m, orders.Total);
    }

    [Fact]
    public void Supplier_csv_lists_article_number_and_quantity_first()
    {
        using var catalog = new TestCatalog();
        OrderList orders = OrderList.Build(MaterialList.Build(Project(), catalog.Store));

        string csv = OrderList.Csv(orders.Suppliers[0]);

        Assert.StartsWith("Art.-Nr.;Menge;Marke;Bez.;Text;Einzelpreis (€);Summe (€);Preisstand;Produktseite;Hinweis\r\n", csv, StringComparison.Ordinal);
        Assert.Contains("02.2CKA002011A6232;1;Busch-Jaeger;20 EUC-914;SCHUKO® Steckdosen-Einsatz mit Steckanschluss alpinweiß;3,88;3,88;2026-11-30;https://", csv, StringComparison.Ordinal);
    }

    [Fact]
    public void Nothing_to_order_gives_an_empty_list()
    {
        using var catalog = new TestCatalog();

        OrderList orders = OrderList.Build(MaterialList.Build(new Project(), catalog.Store));

        Assert.Empty(orders.Suppliers);
        Assert.Equal(0m, orders.Total);
    }

    [Fact]
    public void File_names_follow_the_supplier()
    {
        Assert.Equal("Bestellliste Elektro-Wandelt.csv", OrderList.FileNameOf("Elektro-Wandelt"));
        Assert.Equal("Bestellliste A_B.csv", OrderList.FileNameOf("A/B"));
        Assert.Equal("Bestellliste Ohne Lieferant.csv", OrderList.FileNameOf(" "));
    }
}
