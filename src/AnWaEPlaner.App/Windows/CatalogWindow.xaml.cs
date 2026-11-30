using System.Windows;
using System.Windows.Controls;

using AnWaEPlaner.Core.Catalog;
using AnWaEPlaner.Core.Planning;
using AnWaEPlaner.Core.Services;
using AnWaEPlaner.Services;
using AnWaEPlaner.ViewModels;

using AnWaSoft.Design.Wpf.Controls;
using AnWaSoft.Design.Wpf.Status;

namespace AnWaEPlaner.Windows;

/// <summary>A row of the article list.</summary>
public sealed record CatalogRow(Article Article, int Stock)
{
    public string Origin => Article.IsOwn ? "eigen" : "mitgeliefert";
}

/// <summary>The device database: shipped and own articles, stock, prices and compatibility.</summary>
public partial class CatalogWindow : ChromeWindow
{
    private readonly ICatalogStore _catalog;
    private readonly ICableTableStore _cables;
    private ArticleEditor? _editor;

    public CatalogWindow(ICatalogStore catalog, ISettingsService settings, ICableTableStore cables)
    {
        _catalog = catalog;
        _cables = cables;
        InitializeComponent();
        PaneLayout.Attach(this, settings, "Catalog", ArticlesColumn, DetailsColumn);
        SourceText.Text = "Mitgelieferte Daten: Elektro-Wandelt, Serie Busch-balance® SI, Preise brutto mit Preisstand. "
            + "Kompatibilitäten stammen aus Produkttexten und Produkt-Bundles des Händlers und gelten erst als bestätigt, wenn du sie geprüft hast.";
        Refresh(null);
    }

    private void Refresh(string? select)
    {
        string filter = FilterBox.Text.Trim();
        List<CatalogRow> rows = [.. _catalog.Articles
            .Where(a => filter.Length == 0
                        || a.Type.Contains(filter, StringComparison.CurrentCultureIgnoreCase)
                        || a.Name.Contains(filter, StringComparison.CurrentCultureIgnoreCase)
                        || a.ArticleNumber.Contains(filter, StringComparison.OrdinalIgnoreCase))
            .Select(a => new CatalogRow(a, _catalog.StockOf(a.ArticleNumber)))];
        ArticleGrid.ItemsSource = rows;
        CatalogRow? selected = rows.FirstOrDefault(r => string.Equals(r.Article.ArticleNumber, select, StringComparison.OrdinalIgnoreCase)) ?? rows.FirstOrDefault();
        ArticleGrid.SelectedItem = selected;
        if (selected is null)
        {
            Edit(null);
        }
    }

    private void Edit(Article? article)
    {
        _editor = new ArticleEditor(article, _catalog.Articles, article is null ? 0 : _catalog.StockOf(article.ArticleNumber), _cables.Table.CableTypes);
        EditorPanel.DataContext = _editor;
        DeleteButton.IsEnabled = article is { IsOwn: true };
    }

    private void OnFilterChanged(object sender, TextChangedEventArgs e) => Refresh((ArticleGrid.SelectedItem as CatalogRow)?.Article.ArticleNumber);

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ArticleGrid.SelectedItem is CatalogRow row)
        {
            Edit(row.Article);
        }
    }

    private void OnNewClick(object sender, RoutedEventArgs e)
    {
        ArticleGrid.SelectedItem = null;
        Edit(null);
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        if (_editor is null)
        {
            return;
        }

        (Article? article, int stock, IReadOnlyList<string> problems) = _editor.Build();
        if (article is null)
        {
            MessageDialog.Show(this, "Bitte korrigieren:\n\n• " + string.Join("\n• ", problems), "Artikel speichern", StatusKind.Warning);
            return;
        }

        if (_editor.IsNew && _catalog.Find(article.ArticleNumber) is not null)
        {
            MessageDialog.Show(this, $"Die Art.-Nr. {article.ArticleNumber} gibt es schon. Wähle den Artikel in der Liste, um ihn zu ändern.", "Artikel speichern", StatusKind.Warning);
            return;
        }

        bool ok = true;
        if (_editor.DiffersFromOriginal(article))
        {
            ok = _catalog.SaveOwn(article);
        }

        if (ok && stock != _catalog.StockOf(article.ArticleNumber))
        {
            ok = _catalog.SetStock(article.ArticleNumber, stock);
        }

        if (!ok)
        {
            MessageDialog.Show(this, "Der Artikel konnte nicht gespeichert werden. Details stehen im Protokoll.", "Artikel speichern", StatusKind.Error);
            return;
        }

        Refresh(article.ArticleNumber);
    }

    private void OnDeleteClick(object sender, RoutedEventArgs e)
    {
        if (ArticleGrid.SelectedItem is not CatalogRow { Article.IsOwn: true } row)
        {
            return;
        }

        string text = _catalog.IsShipped(row.Article.ArticleNumber)
            ? $"Deine Änderungen an {row.Article.Type} löschen? Danach gilt wieder der mitgelieferte Eintrag."
            : $"Den eigenen Artikel {row.Article.Type} löschen? Kombinationen, die ihn verwenden, werden als unvollständig angezeigt.";
        if (!MessageDialog.Confirm(this, text, "Eigenen Eintrag löschen", "Löschen", "Abbrechen", StatusKind.Warning))
        {
            return;
        }

        if (!_catalog.DeleteOwn(row.Article.ArticleNumber))
        {
            MessageDialog.Show(this, "Der Eintrag konnte nicht gelöscht werden. Details stehen im Protokoll.", "Eigenen Eintrag löschen", StatusKind.Error);
            return;
        }

        Refresh(row.Article.ArticleNumber);
    }
}
