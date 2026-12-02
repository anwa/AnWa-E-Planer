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

    /// <summary>Distribution board enclosure (Verteiler) with a number of modules.</summary>
    Enclosure,

    /// <summary>Residual current device (FI/RCD).</summary>
    Rcd,

    /// <summary>Miniature circuit breaker (LS).</summary>
    Mcb,

    /// <summary>Flush-mounted box (UP-Dose), sold in packs of <see cref="Article.PackageQuantity"/> pieces.</summary>
    Box,

    /// <summary>Cable of a <see cref="Article.CableType"/>, sold in rings or by the metre (<see cref="Article.PackageQuantity"/> metres).</summary>
    Cable,
}

/// <summary>What an insert provides; used to count the equipment of a room.</summary>
public enum DeviceFunction
{
    Other,

    /// <summary>Socket outlet (Steckdose).</summary>
    Socket,

    /// <summary>Switch or push-button.</summary>
    Switch,

    /// <summary>Data outlet (LAN, RJ45).</summary>
    Data,
}

/// <summary>What a switch insert switches; it decides the symbol of the switch in the diagrams.</summary>
public enum SwitchKind
{
    /// <summary>Off switch (Ausschalter).</summary>
    Off,

    /// <summary>Universal switch for off or two-way circuits (Aus- und Wechselschaltung).</summary>
    OffOrTwoWay,

    /// <summary>Two-way switch (Wechselschalter).</summary>
    TwoWay,

    /// <summary>Double two-way switch (Wechsel/Wechsel-Schaltung).</summary>
    DoubleTwoWay,

    /// <summary>Intermediate switch (Kreuzschalter).</summary>
    Intermediate,

    /// <summary>Series switch (Serienschalter).</summary>
    Series,

    /// <summary>Push-button (Taster).</summary>
    Pushbutton,

    /// <summary>Dimmer.</summary>
    Dimmer,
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

    /// <summary>What an insert provides; <see cref="DeviceFunction.Other"/> for frames, covers and unknown inserts.</summary>
    public DeviceFunction Function { get; set; }

    /// <summary>What a switch insert switches, as its manufacturer names it; null when unknown or no switch.</summary>
    public SwitchKind? SwitchKind { get; set; }

    /// <summary>Number of outlets of an insert (for example 2 for a double data outlet); null counts as 1.</summary>
    public int? Outlets { get; set; }

    /// <summary>Number of modules (TE/PLE) of an enclosure.</summary>
    public int? Modules { get; set; }

    /// <summary>Width of a rail-mounted device in modules (TE).</summary>
    public int? ModuleWidth { get; set; }

    /// <summary>Number of poles of an RCD or MCB.</summary>
    public int? Poles { get; set; }

    /// <summary>Rated current in ampere of an RCD or MCB.</summary>
    public decimal? RatedCurrentA { get; set; }

    /// <summary>Tripping characteristic of an MCB, for example B or C.</summary>
    public string? Characteristic { get; set; }

    /// <summary>Rated residual current of an RCD in milliampere.</summary>
    public int? ResidualCurrentMa { get; set; }

    /// <summary>Type of an RCD, for example A, F or B.</summary>
    public string? RcdType { get; set; }

    /// <summary>Cable type of a cable article as in the cable table, for example "NYM-J 3×1,5".</summary>
    public string? CableType { get; set; }

    /// <summary>Pieces per pack of a box or metres per ring of a cable; null counts as 1.</summary>
    public decimal? PackageQuantity { get; set; }

    /// <summary>Unit of the needed quantity: metres for cables, pieces otherwise.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string Unit => Kind == ArticleKind.Cable ? "m" : "Stk.";

    /// <summary>True for an insert that brings its own cover (for example a socket insert with central plate).</summary>
    public bool IncludesCover { get; set; }

    /// <summary>Article numbers of the inserts a cover fits; empty for other kinds.</summary>
    public List<string> FitsInserts { get; set; } = [];

    /// <summary>Where the compatibility or the included cover comes from.</summary>
    public string? CompatibilitySource { get; set; }

    /// <summary>True when the user has checked the compatibility; unconfirmed compatibility is shown as such.</summary>
    public bool CompatibilityConfirmed { get; set; }

    /// <summary>Supplier the price and the product page belong to, for example Elektro-Wandelt.</summary>
    public string? Supplier { get; set; }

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
        ArticleKind.Cover => "Abdeckung",
        ArticleKind.Enclosure => "Verteiler",
        ArticleKind.Rcd => "FI-Schutzschalter",
        ArticleKind.Mcb => "Leitungsschutzschalter",
        ArticleKind.Box => "UP-Dose",
        _ => "Kabel",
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
        Function = Function,
        SwitchKind = SwitchKind,
        Outlets = Outlets,
        Modules = Modules,
        ModuleWidth = ModuleWidth,
        Poles = Poles,
        RatedCurrentA = RatedCurrentA,
        Characteristic = Characteristic,
        ResidualCurrentMa = ResidualCurrentMa,
        RcdType = RcdType,
        CableType = CableType,
        PackageQuantity = PackageQuantity,
        IncludesCover = IncludesCover,
        FitsInserts = [.. FitsInserts],
        CompatibilitySource = CompatibilitySource,
        CompatibilityConfirmed = CompatibilityConfirmed,
        Supplier = Supplier,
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

        if (Kind == ArticleKind.Enclosure && Modules is not (> 0))
        {
            problems.Add("Ein Verteiler braucht die Anzahl der Teilungseinheiten.");
        }

        if (Kind is ArticleKind.Rcd or ArticleKind.Mcb && (RatedCurrentA is not (> 0) || Poles is not (>= 1 and <= 4)))
        {
            problems.Add("FI- und LS-Schalter brauchen Nennstrom und Polzahl (1 bis 4).");
        }

        if (ModuleWidth is < 1 || Modules is < 1)
        {
            problems.Add("Teilungseinheiten müssen mindestens 1 sein.");
        }

        if (Kind == ArticleKind.Cable && string.IsNullOrWhiteSpace(CableType))
        {
            problems.Add("Ein Kabel braucht den Kabeltyp.");
        }

        if (PackageQuantity is <= 0)
        {
            problems.Add("Die Packungsgröße muss größer als 0 sein.");
        }

        if (Outlets is < 1)
        {
            problems.Add("Die Anzahl der Anschlüsse muss mindestens 1 sein.");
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
