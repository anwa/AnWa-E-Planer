using AnWaEPlaner.Core.Catalog;
using AnWaEPlaner.Core.Services;

using Microsoft.Extensions.Logging.Abstractions;

namespace AnWaEPlaner.Core.Tests;

/// <summary>A catalog store on the shipped data and a temporary user folder.</summary>
internal sealed class TestCatalog : IDisposable
{
    public const string Frame1 = "02.2CKA001725A1555";
    public const string Frame2 = "02.2CKA001725A1558";
    public const string Frame4 = "02.2CKA001725A1561";
    public const string Socket = "02.2CKA002011A6232";
    public const string TwoWay = "02.2CKA001012A1069";
    public const string DoubleTwoWay = "02.2CKA001011A0927";
    public const string Intermediate = "02.2CKA001012A1093";
    public const string Rocker = "02.2CKA001731A2002";
    public const string SeriesRocker = "02.2CKA001731A2005";
    public const string RedRocker = "02.2CKA001731A2016";

    public TestCatalog(string? shippedFolder = null)
    {
        Location = new FixedLocation(shippedFolder ?? Path.Combine(AppContext.BaseDirectory, "Data", "Catalog"),
            Path.Combine(Path.GetTempPath(), "AnWaEPlaner.Tests", Guid.NewGuid().ToString("N")));
        Store = new CatalogStore(NullLogger<CatalogStore>.Instance, Location);
        Store.Load();
    }

    public FixedLocation Location { get; }

    public CatalogStore Store { get; }

    public void Dispose()
    {
        if (Directory.Exists(Location.UserFolder))
        {
            Directory.Delete(Location.UserFolder, recursive: true);
        }
    }

    internal sealed class FixedLocation(string shipped, string user) : ICatalogLocation
    {
        public string ShippedFolder { get; } = shipped;

        public string UserFolder { get; } = user;
    }
}

public sealed class CatalogTests
{
    [Fact]
    public void Shipped_catalog_contains_the_requested_balance_SI_articles_with_source_and_price()
    {
        using var catalog = new TestCatalog();

        Assert.Empty(catalog.Store.Issues);
        string[] types = ["20 EUC-914", "1724-914", "1722-914", "1721-914", "2506-914", "2000/6 US", "2000/6/6 US-101", "2000/7 US", "2505-914", "1789-914"];
        foreach (string type in types)
        {
            Article article = Assert.Single(catalog.Store.Articles, a => a.Type == type);
            Assert.Equal("Busch-Jaeger", article.Brand);
            Assert.NotNull(article.PriceEur);
            Assert.StartsWith("https://www.elektro-wandelt.de/", article.ProductUrl, StringComparison.Ordinal);
            Assert.StartsWith("https://www.elektro-wandelt.de/", article.ImageUrl, StringComparison.Ordinal);
            Assert.Equal("2026-11-30", article.PriceDate);
        }

        // The example of the user: brand, article number, type, text and price as on the supplier page.
        Article example = catalog.Store.Find(TestCatalog.DoubleTwoWay)!;
        Assert.Equal("2000/6/6 US-101", example.Type);
        Assert.Equal("Wippschalter-Einsatz Wechsel/Wechsel-Schaltung", example.Name);
        Assert.Equal(17.08m, example.PriceEur);
    }

    [Fact]
    public void Shipped_compatibility_refers_to_existing_inserts_and_is_not_confirmed()
    {
        using var catalog = new TestCatalog();

        foreach (Article cover in catalog.Store.Articles.Where(a => a.Kind == ArticleKind.Cover))
        {
            Assert.NotEmpty(cover.FitsInserts);
            Assert.All(cover.FitsInserts, number => Assert.Equal(ArticleKind.Insert, catalog.Store.Find(number)?.Kind));
            Assert.False(cover.CompatibilityConfirmed);
            Assert.False(string.IsNullOrWhiteSpace(cover.CompatibilitySource));
        }

        Article socket = catalog.Store.Find(TestCatalog.Socket)!;
        Assert.True(socket.IncludesCover);
        Assert.Equal([1, 2, 3, 4], catalog.Store.Articles.Where(a => a.Kind == ArticleKind.Frame).Select(a => a.Gangs!.Value));
    }

    [Fact]
    public void Own_entry_replaces_the_shipped_entry_and_deleting_it_restores_the_shipped_one()
    {
        using var catalog = new TestCatalog();
        Article changed = catalog.Store.Find(TestCatalog.Rocker)!.Clone();
        changed.PriceEur = 2.50m;
        changed.CompatibilityConfirmed = true;

        Assert.True(catalog.Store.SaveOwn(changed));
        var reloaded = new CatalogStore(NullLogger<CatalogStore>.Instance, catalog.Location);
        reloaded.Load();
        Assert.Equal(2.50m, reloaded.Find(TestCatalog.Rocker)!.PriceEur);
        Assert.True(reloaded.Find(TestCatalog.Rocker)!.IsOwn);

        Assert.True(reloaded.DeleteOwn(TestCatalog.Rocker));
        Assert.Equal(2.38m, reloaded.Find(TestCatalog.Rocker)!.PriceEur);
        Assert.False(reloaded.Find(TestCatalog.Rocker)!.IsOwn);
    }

    [Fact]
    public void Own_entry_saved_without_device_function_takes_it_from_the_shipped_entry()
    {
        using var catalog = new TestCatalog();
        Article socket = catalog.Store.Find(TestCatalog.Socket)!.Clone();
        socket.Function = DeviceFunction.Other;
        socket.Outlets = null;
        socket.CompatibilityConfirmed = true;
        Article own = new() { ArticleNumber = "OWN-INSERT", Type = "X", Name = "Eigener Einsatz", Kind = ArticleKind.Insert };
        Assert.True(catalog.Store.SaveOwn(socket));
        Assert.True(catalog.Store.SaveOwn(own));

        var reloaded = new CatalogStore(NullLogger<CatalogStore>.Instance, catalog.Location);
        reloaded.Load();

        Article repaired = reloaded.Find(TestCatalog.Socket)!;
        Assert.Equal((DeviceFunction.Socket, true, true), (repaired.Function, repaired.IsOwn, repaired.CompatibilityConfirmed));
        Assert.Equal(DeviceFunction.Other, reloaded.Find("OWN-INSERT")!.Function);
    }

    [Fact]
    public void Stock_is_saved_and_zero_removes_it()
    {
        using var catalog = new TestCatalog();

        Assert.True(catalog.Store.SetStock(TestCatalog.Socket, 12));
        var reloaded = new CatalogStore(NullLogger<CatalogStore>.Instance, catalog.Location);
        reloaded.Load();
        Assert.Equal(12, reloaded.StockOf(TestCatalog.Socket));

        Assert.True(reloaded.SetStock(TestCatalog.Socket, 0));
        Assert.Equal(0, reloaded.StockOf(TestCatalog.Socket));
        Assert.Equal("{}", File.ReadAllText(Path.Combine(catalog.Location.UserFolder, CatalogStore.InventoryFileName)).Trim());
    }

    [Fact]
    public void Invalid_entry_is_reported_and_skipped_without_discarding_the_file()
    {
        string folder = Path.Combine(Path.GetTempPath(), "AnWaEPlaner.Tests", Guid.NewGuid().ToString("N"));
        try
        {
            JsonFile.WriteAtomically(Path.Combine(folder, "test.json"), new CatalogFile
            {
                Articles =
                [
                    new Article { ArticleNumber = "A1", Type = "1721", Kind = ArticleKind.Frame, Gangs = 1 },
                    new Article { ArticleNumber = "A2", Type = "kaputt", Kind = ArticleKind.Frame, Gangs = 0 },
                ],
            });
            using var catalog = new TestCatalog(folder);

            Assert.NotNull(catalog.Store.Find("A1"));
            Assert.Null(catalog.Store.Find("A2"));
            Assert.Contains(catalog.Store.Issues, i => i.Contains("A2", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
