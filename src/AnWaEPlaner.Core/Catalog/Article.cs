namespace AnWaEPlaner.Core.Catalog;

/// <summary>Role of an article in a switch combination.</summary>
public enum ArticleKind
{
    /// <summary>Cover frame with one or more gangs; the base of every combination.</summary>
    Frame,

    /// <summary>Flush-mounted device insert (switch, socket, ...) that sits in one gang of a frame.</summary>
    Insert,

    /// <summary>Cover of an insert, for example a rocker; fits only the inserts it lists.</summary>
    Cover,
}

/// <summary>
/// One article of the catalog. Technical values, prices and compatibility come from manufacturer or supplier data;
/// a value that is not known stays null.
/// </summary>
public sealed class Article
{
    /// <summary>Article number of the supplier, the key of the article (for example <c>02.2CKA001011A0927</c>).</summary>
    public string ArticleNumber { get; set; } = string.Empty;

    /// <summary>Manufacturer (for example Busch-Jaeger).</summary>
    public string Brand { get; set; } = string.Empty;

    /// <summary>Type designation of the manufacturer (for example <c>2000/6/6 US-101</c>).</summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>Product text (for example "Wippschalter-Einsatz Wechsel/Wechsel-Schaltung").</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>European article number, when known.</summary>
    public string? Ean { get; set; }

    public ArticleKind Kind { get; set; }

    /// <summary>
    /// Design line of the visible part (for example "Busch-balance SI"). Frames, covers and inserts with their own
    /// cover carry it; inserts that are hidden behind a cover leave it empty.
    /// </summary>
    public string? DesignLine { get; set; }

    /// <summary>Number of gangs of a frame; null for other kinds.</summary>
    public int? Gangs { get; set; }

    /// <summary>True for an insert that brings its own cover (for example a socket insert with central plate).</summary>
    public bool IncludesCover { get; set; }

    /// <summary>Article numbers of the inserts a cover fits; empty for other kinds.</summary>
    public List<string> FitsInserts { get; set; } = [];

    /// <summary>Where the compatibility or the included cover comes from.</summary>
    public string? CompatibilitySource { get; set; }

    /// <summary>True when the user has checked the compatibility; unconfirmed compatibility is shown as such.</summary>
    public bool CompatibilityConfirmed { get; set; }

    /// <summary>Gross unit price in euro, when known.</summary>
    public decimal? PriceEur { get; set; }

    /// <summary>Date the price was read (yyyy-MM-dd).</summary>
    public string? PriceDate { get; set; }

    /// <summary>Product page of the supplier, the source of the data and the price.</summary>
    public string? ProductUrl { get; set; }

    /// <summary>Product image of the supplier.</summary>
    public string? ImageUrl { get; set; }

    /// <summary>True for an entry the user created or changed (stored in the per-user folder).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsOwn { get; set; }

    /// <summary>Text for selection lists: type designation and product text.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string DisplayName => string.IsNullOrWhiteSpace(Type) ? Name : $"{Type} – {Name}";

    /// <summary>German name of the kind.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string KindText => KindName(Kind);

    public static string KindName(ArticleKind kind) => kind switch
    {
        ArticleKind.Frame => "Rahmen",
        ArticleKind.Insert => "Einsatz",
        _ => "Abdeckung",
    };

    public Article Clone() => new()
    {
        ArticleNumber = ArticleNumber,
        Brand = Brand,
        Type = Type,
        Name = Name,
        Ean = Ean,
        Kind = Kind,
        DesignLine = DesignLine,
        Gangs = Gangs,
        IncludesCover = IncludesCover,
        FitsInserts = [.. FitsInserts],
        CompatibilitySource = CompatibilitySource,
        CompatibilityConfirmed = CompatibilityConfirmed,
        PriceEur = PriceEur,
        PriceDate = PriceDate,
        ProductUrl = ProductUrl,
        ImageUrl = ImageUrl,
        IsOwn = IsOwn,
    };

    /// <summary>Problems that make the entry unusable for planning; empty when the entry is valid.</summary>
    public IReadOnlyList<string> Validate()
    {
        var problems = new List<string>();
        if (string.IsNullOrWhiteSpace(ArticleNumber))
        {
            problems.Add("Die Artikelnummer fehlt.");
        }

        if (string.IsNullOrWhiteSpace(Name) && string.IsNullOrWhiteSpace(Type))
        {
            problems.Add("Bezeichnung oder Text fehlt.");
        }

        if (Kind == ArticleKind.Frame && Gangs is not (>= 1 and <= 10))
        {
            problems.Add("Ein Rahmen braucht 1 bis 10 Felder.");
        }

        if (PriceEur is < 0)
        {
            problems.Add("Der Preis darf nicht negativ sein.");
        }

        return problems;
    }
}

/// <summary>A catalog file: its source and its articles.</summary>
public sealed class CatalogFile
{
    /// <summary>Supplier and page the data was read from.</summary>
    public string? Source { get; set; }

    /// <summary>Date the data was read (yyyy-MM-dd).</summary>
    public string? RetrievedOn { get; set; }

    public List<Article> Articles { get; set; } = [];
}
