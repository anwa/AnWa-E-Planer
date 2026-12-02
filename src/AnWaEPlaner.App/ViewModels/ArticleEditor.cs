using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json;

using AnWaEPlaner.Core.Catalog;
using AnWaEPlaner.Core.Services;

namespace AnWaEPlaner.ViewModels;

/// <summary>A kind with its German name, for the selection list.</summary>
public sealed record KindOption(ArticleKind Kind, string Text);

/// <summary>A device function with its German name, for the selection list.</summary>
public sealed record FunctionOption(DeviceFunction Function, string Text);

/// <summary>A switch kind in a selection list; <see cref="Kind"/> null stands for "not stated".</summary>
public sealed record SwitchKindOption(SwitchKind? Kind, string Text);

/// <summary>An insert in the compatibility list of a cover.</summary>
public sealed class InsertChoice(Article insert, bool selected) : ObservableObject
{
    private bool _selected = selected;

    public Article Insert { get; } = insert;

    public bool Selected
    {
        get => _selected;
        set => SetProperty(ref _selected, value);
    }
}

/// <summary>Editable copy of an article for the catalog window; values are text until they are saved.</summary>
public sealed class ArticleEditor : ObservableObject
{
    private static readonly CultureInfo s_german = CultureInfo.GetCultureInfo("de-DE");

    private readonly Article? _original;
    private ArticleKind _kind;

    public ArticleEditor(Article? original, IReadOnlyList<Article> catalog, int stock, IEnumerable<string>? cableTypes = null)
    {
        static IReadOnlyList<string> Values(IEnumerable<string?> values)
            => [.. values.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v!.Trim()).Distinct(StringComparer.CurrentCultureIgnoreCase).Order(StringComparer.CurrentCulture)];

        // The values the catalog already uses, offered in editable selection lists.
        Brands = Values(catalog.Select(a => a.Brand));
        Suppliers = Values(catalog.Select(a => a.Supplier));
        DesignLines = Values(catalog.Select(a => a.DesignLine));
        Characteristics = Values(catalog.Select(a => a.Characteristic));
        RcdTypes = Values(catalog.Select(a => a.RcdType));
        CableTypes = Values(catalog.Select(a => a.CableType).Concat(cableTypes ?? []));
        _original = original;
        Article source = original ?? new Article { Brand = "Busch-Jaeger", DesignLine = "Busch-balance SI", Kind = ArticleKind.Insert };
        _kind = source.Kind;
        ArticleNumber = source.ArticleNumber;
        Brand = source.Brand;
        Type = source.Type;
        Name = source.Name;
        Ean = source.Ean ?? string.Empty;
        DesignLine = source.DesignLine ?? string.Empty;
        Gangs = source.Gangs?.ToString(s_german) ?? string.Empty;
        Modules = source.Modules?.ToString(s_german) ?? string.Empty;
        ModuleWidth = source.ModuleWidth?.ToString(s_german) ?? string.Empty;
        Poles = source.Poles?.ToString(s_german) ?? string.Empty;
        RatedCurrent = source.RatedCurrentA?.ToString("0.##", s_german) ?? string.Empty;
        Characteristic = source.Characteristic ?? string.Empty;
        ResidualCurrent = source.ResidualCurrentMa?.ToString(s_german) ?? string.Empty;
        RcdType = source.RcdType ?? string.Empty;
        CableType = source.CableType ?? string.Empty;
        Function = source.Function;
        SwitchKind = source.SwitchKind;
        Outlets = source.Outlets?.ToString(s_german) ?? string.Empty;
        PackageQuantity = source.PackageQuantity?.ToString("0.##", s_german) ?? string.Empty;
        IncludesCover = source.IncludesCover;
        CompatibilitySource = source.CompatibilitySource ?? string.Empty;
        CompatibilityConfirmed = source.CompatibilityConfirmed;
        Price = source.PriceEur?.ToString("0.00", s_german) ?? string.Empty;
        Supplier = source.Supplier ?? string.Empty;
        PriceDate = DateTime.TryParseExact(source.PriceDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date) ? date : null;
        ProductUrl = source.ProductUrl ?? string.Empty;
        ImageUrl = source.ImageUrl ?? string.Empty;
        Stock = stock.ToString(s_german);
        foreach (Article insert in catalog.Where(a => a.Kind == ArticleKind.Insert && !a.IncludesCover))
        {
            InsertChoices.Add(new InsertChoice(insert, source.FitsInserts.Contains(insert.ArticleNumber, StringComparer.OrdinalIgnoreCase)));
        }
    }

    public static IReadOnlyList<KindOption> Kinds { get; } =
        [.. Enum.GetValues<ArticleKind>().Select(k => new KindOption(k, Article.KindName(k)))];

    public static IReadOnlyList<FunctionOption> Functions { get; } =
    [
        new(DeviceFunction.Socket, "Steckdose"),
        new(DeviceFunction.Switch, "Schalter/Taster"),
        new(DeviceFunction.Data, "Datenanschluss (LAN)"),
        new(DeviceFunction.Other, "Sonstiges"),
    ];

    public static IReadOnlyList<SwitchKindOption> SwitchKinds { get; } =
    [
        new(null, "nicht angegeben"),
        new(Core.Catalog.SwitchKind.Off, "Ausschalter"),
        new(Core.Catalog.SwitchKind.OffOrTwoWay, "Aus- und Wechselschalter"),
        new(Core.Catalog.SwitchKind.TwoWay, "Wechselschalter"),
        new(Core.Catalog.SwitchKind.DoubleTwoWay, "Doppelwechselschalter"),
        new(Core.Catalog.SwitchKind.Intermediate, "Kreuzschalter"),
        new(Core.Catalog.SwitchKind.Series, "Serienschalter"),
        new(Core.Catalog.SwitchKind.Pushbutton, "Taster"),
        new(Core.Catalog.SwitchKind.Dimmer, "Dimmer"),
    ];

    /// <summary>What a switch insert switches, as the manufacturer names it; decides the symbol in the diagrams.</summary>
    public SwitchKind? SwitchKind { get; set; }

    /// <summary>What an insert provides; counted by the minimum equipment check.</summary>
    public DeviceFunction Function { get; set; }

    /// <summary>Number of outlets of an insert as text, for example 2 for a double data outlet.</summary>
    public string Outlets { get; set; } = string.Empty;

    public bool IsNew => _original is null;

    /// <summary>The article number is the key; it can be entered only for a new entry.</summary>
    public bool CanEditNumber => IsNew;

    public string Origin => _original switch
    {
        null => "Neuer eigener Eintrag",
        { IsOwn: true } => "Eigener Eintrag",
        _ => "Mitgelieferter Eintrag – Änderungen werden als eigener Eintrag gespeichert",
    };

    public ArticleKind Kind
    {
        get => _kind;
        set
        {
            if (SetProperty(ref _kind, value))
            {
                OnPropertyChanged(nameof(IsFrame));
                OnPropertyChanged(nameof(IsInsert));
                OnPropertyChanged(nameof(IsCover));
                OnPropertyChanged(nameof(IsEnclosure));
                OnPropertyChanged(nameof(IsRailDevice));
                OnPropertyChanged(nameof(IsRcd));
                OnPropertyChanged(nameof(IsMcb));
                OnPropertyChanged(nameof(IsCable));
                OnPropertyChanged(nameof(HasPackage));
            }
        }
    }

    public bool IsFrame => Kind == ArticleKind.Frame;

    public bool IsInsert => Kind == ArticleKind.Insert;

    public bool IsCover => Kind == ArticleKind.Cover;

    public bool IsEnclosure => Kind == ArticleKind.Enclosure;

    public bool IsRailDevice => Kind is ArticleKind.Rcd or ArticleKind.Mcb;

    public bool IsRcd => Kind == ArticleKind.Rcd;

    public bool IsMcb => Kind == ArticleKind.Mcb;

    public bool IsCable => Kind == ArticleKind.Cable;

    public bool HasPackage => Kind is ArticleKind.Box or ArticleKind.Cable;

    public string CableType { get; set; }

    public string PackageQuantity { get; set; }

    public string Modules { get; set; }

    public string ModuleWidth { get; set; }

    public string Poles { get; set; }

    public string RatedCurrent { get; set; }

    public string Characteristic { get; set; }

    public string ResidualCurrent { get; set; }

    public string RcdType { get; set; }

    public string ArticleNumber { get; set; }

    public string Brand { get; set; }

    public string Type { get; set; }

    public string Name { get; set; }

    public string Ean { get; set; }

    public string DesignLine { get; set; }

    public string Gangs { get; set; }

    public bool IncludesCover { get; set; }

    public string CompatibilitySource { get; set; }

    public bool CompatibilityConfirmed { get; set; }

    public string Price { get; set; }

    public string Supplier { get; set; }

    /// <summary>Date of the price; saved as yyyy-MM-dd.</summary>
    public DateTime? PriceDate { get; set; }

    public IReadOnlyList<string> Brands { get; }

    public IReadOnlyList<string> Suppliers { get; }

    public IReadOnlyList<string> DesignLines { get; }

    public IReadOnlyList<string> Characteristics { get; }

    public IReadOnlyList<string> RcdTypes { get; }

    public IReadOnlyList<string> CableTypes { get; }

    public string ProductUrl { get; set; }

    private string _imageUrl = string.Empty;

    public string ImageUrl
    {
        get => _imageUrl;
        set
        {
            if (SetProperty(ref _imageUrl, value))
            {
                OnPropertyChanged(nameof(ImagePreview));
            }
        }
    }

    /// <summary>The image address when it is an absolute http(s) address, otherwise null.</summary>
    public string? ImagePreview => Uri.TryCreate(ImageUrl, UriKind.Absolute, out Uri? uri) && uri.Scheme is "http" or "https" ? ImageUrl : null;

    public string Stock { get; set; }

    public ObservableCollection<InsertChoice> InsertChoices { get; } = [];

    /// <summary>
    /// Builds the article and the stock from the input; returns the problems instead when the input is not valid.
    /// </summary>
    public (Article? Article, int Stock, IReadOnlyList<string> Problems) Build()
    {
        var problems = new List<string>();
        int? gangs = null;
        if (IsFrame)
        {
            if (int.TryParse(Gangs, NumberStyles.Integer, s_german, out int value))
            {
                gangs = value;
            }
            else
            {
                problems.Add("Die Anzahl der Felder ist keine ganze Zahl.");
            }
        }

        int? Whole(string text, bool applies, string label)
        {
            if (!applies || string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            if (int.TryParse(text, NumberStyles.Integer, s_german, out int value))
            {
                return value;
            }

            problems.Add($"{label} ist keine ganze Zahl.");
            return null;
        }

        int? modules = Whole(Modules, IsEnclosure, "Die Anzahl der Teilungseinheiten");
        int? outlets = Whole(Outlets, IsInsert, "Die Anzahl der Anschlüsse");
        int? moduleWidth = Whole(ModuleWidth, IsRailDevice, "Die Breite in TE");
        int? poles = Whole(Poles, IsRailDevice, "Die Polzahl");
        int? residual = Whole(ResidualCurrent, IsRcd, "Der Fehlerstrom");
        decimal? rated = null;
        if (IsRailDevice && !string.IsNullOrWhiteSpace(RatedCurrent))
        {
            if (decimal.TryParse(RatedCurrent.Replace("A", string.Empty, StringComparison.Ordinal).Trim(), NumberStyles.Number, s_german, out decimal value))
            {
                rated = value;
            }
            else
            {
                problems.Add("Der Nennstrom ist keine Zahl.");
            }
        }

        decimal? package = null;
        if (HasPackage && !string.IsNullOrWhiteSpace(PackageQuantity))
        {
            if (decimal.TryParse(PackageQuantity, NumberStyles.Number, s_german, out decimal value))
            {
                package = value;
            }
            else
            {
                problems.Add("Die Packungsgröße ist keine Zahl.");
            }
        }

        decimal? price = null;
        if (!string.IsNullOrWhiteSpace(Price))
        {
            if (decimal.TryParse(Price.Replace("€", string.Empty, StringComparison.Ordinal).Trim(), NumberStyles.Number, s_german, out decimal value))
            {
                price = decimal.Round(value, 2);
            }
            else
            {
                problems.Add("Der Preis ist keine Zahl (Beispiel: 17,08).");
            }
        }

        if (!int.TryParse(string.IsNullOrWhiteSpace(Stock) ? "0" : Stock, NumberStyles.Integer, s_german, out int stock) || stock < 0)
        {
            problems.Add("Der Bestand muss eine ganze Zahl ab 0 sein.");
        }

        var article = new Article
        {
            ArticleNumber = ArticleNumber.Trim(),
            Brand = Brand.Trim(),
            Type = Type.Trim(),
            Name = Name.Trim(),
            Ean = Optional(Ean),
            Kind = Kind,
            DesignLine = Optional(DesignLine),
            Gangs = gangs,
            Function = IsInsert ? Function : DeviceFunction.Other,
            SwitchKind = IsInsert && Function == DeviceFunction.Switch ? SwitchKind : null,
            Outlets = outlets,
            Modules = modules,
            ModuleWidth = moduleWidth,
            Poles = poles,
            RatedCurrentA = rated,
            Characteristic = IsMcb ? Optional(Characteristic) : null,
            ResidualCurrentMa = residual,
            RcdType = IsRcd ? Optional(RcdType) : null,
            CableType = IsCable ? Optional(CableType) : null,
            PackageQuantity = package,
            IncludesCover = IsInsert && IncludesCover,
            FitsInserts = IsCover ? [.. InsertChoices.Where(c => c.Selected).Select(c => c.Insert.ArticleNumber)] : [],
            CompatibilitySource = Optional(CompatibilitySource),
            CompatibilityConfirmed = CompatibilityConfirmed,
            Supplier = Optional(Supplier),
            PriceEur = price,
            PriceDate = PriceDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ProductUrl = Optional(ProductUrl),
            ImageUrl = Optional(ImageUrl),
        };
        problems.AddRange(article.Validate());
        return problems.Count > 0 ? (null, 0, problems) : (article, stock, []);
    }

    /// <summary>True when the article data differs from the original (the stock is not part of it).</summary>
    public bool DiffersFromOriginal(Article article)
        => _original is null || JsonSerializer.Serialize(article, JsonFile.Options) != JsonSerializer.Serialize(_original, JsonFile.Options);

    private static string? Optional(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
