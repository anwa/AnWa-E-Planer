using System.Text.Json;

using AnWaEPlaner.Core.Services;

using Microsoft.Extensions.Logging;

namespace AnWaEPlaner.Core.Catalog;

/// <summary>The article catalog: shipped data, the user's own entries and the user's stock.</summary>
public interface ICatalogStore
{
    /// <summary>All articles, own entries replacing shipped entries with the same article number.</summary>
    IReadOnlyList<Article> Articles { get; }

    /// <summary>Files or entries that could not be loaded, as text for the user.</summary>
    IReadOnlyList<string> Issues { get; }

    /// <summary>Raised after the articles or the stock changed.</summary>
    event EventHandler? Changed;

    void Load();

    Article? Find(string? articleNumber);

    /// <summary>Quantity the user has in stock ("Mein Bestand"); 0 when nothing is recorded.</summary>
    int StockOf(string articleNumber);

    /// <summary>Saves the stock of an article; false when the file could not be written.</summary>
    bool SetStock(string articleNumber, int quantity);

    /// <summary>Saves an own entry (new or replacing a shipped one); false when the file could not be written.</summary>
    bool SaveOwn(Article article);

    /// <summary>Removes an own entry; a shipped entry with the same number becomes visible again.</summary>
    bool DeleteOwn(string articleNumber);

    /// <summary>True when the shipped catalog has an entry with this number.</summary>
    bool IsShipped(string articleNumber);
}

/// <summary>Folders of the catalog.</summary>
public interface ICatalogLocation
{
    /// <summary>Folder of the shipped catalog files (read-only, next to the executable).</summary>
    string ShippedFolder { get; }

    /// <summary>Folder of the user's catalog files.</summary>
    string UserFolder { get; }
}

/// <summary><c>Data\Catalog</c> next to the executable and <c>%LOCALAPPDATA%\AnWa-E-Planer\Catalog</c>.</summary>
public sealed class CatalogLocation(IUserDataLocation userData) : ICatalogLocation
{
    public string ShippedFolder { get; } = Path.Combine(AppContext.BaseDirectory, "Data", "Catalog");

    public string UserFolder { get; } = Path.Combine(userData.DirectoryPath, "Catalog");
}

/// <summary>
/// Loads the shipped catalog files (<c>*.json</c>, read-only) and the user's files <c>own-articles.json</c> and
/// <c>inventory.json</c>. The user's files are written atomically; the shipped files are never written.
/// </summary>
public sealed class CatalogStore(ILogger<CatalogStore> logger, ICatalogLocation location) : ICatalogStore
{
    public const string OwnFileName = "own-articles.json";
    public const string InventoryFileName = "inventory.json";

    private readonly Dictionary<string, Article> _shipped = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Article> _own = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, int> _stock = new(StringComparer.OrdinalIgnoreCase);
    private List<Article> _articles = [];
    private readonly List<string> _issues = [];

    public IReadOnlyList<Article> Articles => _articles;

    public IReadOnlyList<string> Issues => _issues;

    public event EventHandler? Changed;

    private string OwnPath => Path.Combine(location.UserFolder, OwnFileName);

    private string InventoryPath => Path.Combine(location.UserFolder, InventoryFileName);

    public void Load()
    {
        _shipped.Clear();
        _own.Clear();
        _issues.Clear();

        if (Directory.Exists(location.ShippedFolder))
        {
            foreach (string file in Directory.EnumerateFiles(location.ShippedFolder, "*.json").Order(StringComparer.OrdinalIgnoreCase))
            {
                LoadFile(file, _shipped, own: false);
            }
        }

        if (File.Exists(OwnPath))
        {
            LoadFile(OwnPath, _own, own: true);
            RepairOwnFunctions();
        }

        _stock = LoadStock();
        Rebuild();
    }

    public Article? Find(string? articleNumber)
        => articleNumber is null ? null : _articles.FirstOrDefault(a => string.Equals(a.ArticleNumber, articleNumber, StringComparison.OrdinalIgnoreCase));

    public int StockOf(string articleNumber) => _stock.TryGetValue(articleNumber, out int quantity) ? quantity : 0;

    public bool SetStock(string articleNumber, int quantity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(articleNumber);
        ArgumentOutOfRangeException.ThrowIfNegative(quantity);
        var next = new Dictionary<string, int>(_stock, StringComparer.OrdinalIgnoreCase);
        if (quantity == 0)
        {
            next.Remove(articleNumber);
        }
        else
        {
            next[articleNumber] = quantity;
        }

        if (!TryWrite(InventoryPath, new SortedDictionary<string, int>(next, StringComparer.OrdinalIgnoreCase)))
        {
            return false;
        }

        _stock = next;
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public bool SaveOwn(Article article)
    {
        ArgumentNullException.ThrowIfNull(article);
        if (article.Validate().Count > 0)
        {
            throw new ArgumentException("The article is not valid.", nameof(article));
        }

        Article copy = article.Clone();
        copy.IsOwn = true;
        var next = new Dictionary<string, Article>(_own, StringComparer.OrdinalIgnoreCase) { [copy.ArticleNumber] = copy };
        if (!WriteOwn(next))
        {
            return false;
        }

        _own[copy.ArticleNumber] = copy;
        Rebuild();
        return true;
    }

    public bool DeleteOwn(string articleNumber)
    {
        var next = new Dictionary<string, Article>(_own, StringComparer.OrdinalIgnoreCase);
        if (!next.Remove(articleNumber) || !WriteOwn(next))
        {
            return false;
        }

        _own.Remove(articleNumber);
        Rebuild();
        return true;
    }

    public bool IsShipped(string articleNumber) => _shipped.ContainsKey(articleNumber);

    private bool WriteOwn(Dictionary<string, Article> entries)
        => TryWrite(OwnPath, new CatalogFile
        {
            Source = "Eigene Einträge",
            Articles = [.. entries.Values.OrderBy(a => a.Kind).ThenBy(a => a.Type, StringComparer.CurrentCulture)],
        });

    private void Rebuild()
    {
        var merged = new Dictionary<string, Article>(_shipped, StringComparer.OrdinalIgnoreCase);
        foreach ((string number, Article article) in _own)
        {
            merged[number] = article;
        }

        _articles = [.. merged.Values.OrderBy(a => a.Kind).ThenBy(a => a.Gangs ?? 0).ThenBy(a => a.Type, StringComparer.CurrentCulture)];
        Changed?.Invoke(this, EventArgs.Empty);
    }

    // One invalid entry is reported and skipped; it does not discard the whole file.
    private void LoadFile(string file, Dictionary<string, Article> target, bool own)
    {
        CatalogFile? content;
        try
        {
            content = JsonFile.Read<CatalogFile>(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            logger.LogError(ex, "The catalog file {File} could not be read.", file);
            _issues.Add($"{Path.GetFileName(file)}: Die Datei konnte nicht gelesen werden ({ex.Message}).");
            return;
        }

        foreach (Article article in content?.Articles ?? [])
        {
            IReadOnlyList<string> problems = article.Validate();
            if (problems.Count > 0)
            {
                _issues.Add($"{Path.GetFileName(file)}: {article.ArticleNumber} {article.Type} übersprungen – {string.Join(" ", problems)}");
                continue;
            }

            article.IsOwn = own;
            target[article.ArticleNumber] = article;
        }
    }

    /// <summary>
    /// The device database of versions up to 0.8.2 saved own entries without device function and outlets, because the
    /// editor did not have these fields. An own entry with function <see cref="DeviceFunction.Other"/> therefore takes
    /// function and outlets of the shipped entry with the same article number. The file is not changed.
    /// </summary>
    private void RepairOwnFunctions()
    {
        foreach (Article own in _own.Values.Where(a => a.Kind == ArticleKind.Insert && a.Function == DeviceFunction.Other))
        {
            if (_shipped.TryGetValue(own.ArticleNumber, out Article? shipped) && shipped.Function != DeviceFunction.Other)
            {
                own.Function = shipped.Function;
                own.Outlets ??= shipped.Outlets;
            }
        }
    }

    private Dictionary<string, int> LoadStock()
    {
        if (!File.Exists(InventoryPath))
        {
            return new(StringComparer.OrdinalIgnoreCase);
        }

        try
        {
            Dictionary<string, int> values = JsonFile.Read<Dictionary<string, int>>(InventoryPath) ?? [];
            return new(values.Where(v => v.Value > 0), StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            logger.LogError(ex, "The inventory file {File} could not be read.", InventoryPath);
            _issues.Add($"{InventoryFileName}: Der Bestand konnte nicht gelesen werden ({ex.Message}).");
            return new(StringComparer.OrdinalIgnoreCase);
        }
    }

    private bool TryWrite<T>(string path, T value)
    {
        try
        {
            JsonFile.WriteAtomically(path, value);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogError(ex, "The catalog file {File} could not be written.", path);
            return false;
        }
    }
}
