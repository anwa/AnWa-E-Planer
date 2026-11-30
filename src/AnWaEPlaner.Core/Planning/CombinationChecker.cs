using AnWaEPlaner.Core.Catalog;
using AnWaEPlaner.Core.Projects;

namespace AnWaEPlaner.Core.Planning;

/// <summary>Result state of a check; the names match the status kinds of the design library.</summary>
public enum CheckState
{
    Ok,
    Warning,
    Error,
}

/// <summary>
/// One finding of the check; <see cref="Field"/> is the 1-based gang or null for the whole combination, and
/// <see cref="Detail"/> holds background such as the source of an unconfirmed compatibility.
/// </summary>
public sealed record CheckIssue(CheckState State, string Text, int? Field = null, string? Detail = null);

/// <summary>Result of the check of one combination.</summary>
public sealed record CheckResult(IReadOnlyList<CheckIssue> Issues)
{
    public CheckState State => Issues.Count == 0 ? CheckState.Ok : Issues.Max(i => i.State);

    public string Summary => State switch
    {
        CheckState.Ok => "Vollständig",
        CheckState.Warning => "Prüfen",
        _ => "Unvollständig",
    };
}

/// <summary>
/// Checks a combination against the catalog: a frame, an insert in every field, a cover that fits the insert unless
/// the insert brings its own cover, and visible parts of the frame's design line. This class owns the compatibility
/// rules; the GUI and the material list use it.
/// </summary>
public static class CombinationChecker
{
    public static CheckResult Check(Combination combination, ICatalogStore catalog)
    {
        ArgumentNullException.ThrowIfNull(combination);
        ArgumentNullException.ThrowIfNull(catalog);
        var issues = new List<CheckIssue>();

        Article? frame = catalog.Find(combination.FrameArticleNumber);
        if (combination.FrameArticleNumber is null)
        {
            issues.Add(new(CheckState.Error, "Kein Rahmen gewählt."));
        }
        else if (frame is null)
        {
            issues.Add(new(CheckState.Error, $"Der Rahmen {combination.FrameArticleNumber} ist nicht im Katalog."));
        }
        else if (frame.Kind != ArticleKind.Frame)
        {
            issues.Add(new(CheckState.Error, $"{frame.Type} ist kein Rahmen."));
            frame = null;
        }
        else if (frame.Gangs != combination.Fields.Count)
        {
            issues.Add(new(CheckState.Error, $"Der Rahmen hat {frame.Gangs} Felder, geplant sind {combination.Fields.Count}."));
        }

        for (int i = 0; i < combination.Fields.Count; i++)
        {
            CheckField(combination.Fields[i], i + 1, frame, catalog, issues);
        }

        return new CheckResult(issues);
    }

    /// <summary>Covers of the catalog that fit the insert and the design line of the frame.</summary>
    public static IReadOnlyList<Article> CompatibleCovers(Article? insert, Article? frame, IEnumerable<Article> articles)
    {
        if (insert is null || insert.IncludesCover)
        {
            return [];
        }

        return [.. articles.Where(a => a.Kind == ArticleKind.Cover
                                   && a.FitsInserts.Contains(insert.ArticleNumber, StringComparer.OrdinalIgnoreCase)
                                   && SameDesignLine(frame, a))];
    }

    /// <summary>Inserts that can be used in a frame: inserts without own cover, or with a cover of its design line.</summary>
    public static IReadOnlyList<Article> UsableInserts(Article? frame, IEnumerable<Article> articles)
        => [.. articles.Where(a => a.Kind == ArticleKind.Insert && (!a.IncludesCover || SameDesignLine(frame, a)))];

    // Unknown design lines are not judged.
    private static bool SameDesignLine(Article? frame, Article visible)
        => frame?.DesignLine is null || visible.DesignLine is null
           || string.Equals(frame.DesignLine, visible.DesignLine, StringComparison.OrdinalIgnoreCase);

    private static void CheckField(Field field, int number, Article? frame, ICatalogStore catalog, List<CheckIssue> issues)
    {
        string prefix = $"Feld {number}: ";
        Article? insert = catalog.Find(field.InsertArticleNumber);
        if (field.InsertArticleNumber is null)
        {
            issues.Add(new(CheckState.Error, prefix + "kein Gerät gewählt.", number));
            return;
        }

        if (insert is null || insert.Kind != ArticleKind.Insert)
        {
            issues.Add(new(CheckState.Error, prefix + $"das Gerät {field.InsertArticleNumber} ist nicht im Katalog.", number));
            return;
        }

        Article? cover = catalog.Find(field.CoverArticleNumber);
        if (insert.IncludesCover)
        {
            if (field.CoverArticleNumber is not null)
            {
                issues.Add(new(CheckState.Error, prefix + $"{insert.Type} bringt die Abdeckung mit; eine zusätzliche Abdeckung passt nicht.", number));
            }

            CheckDesignLine(insert, frame, prefix, number, issues);
            if (!insert.CompatibilityConfirmed)
            {
                issues.Add(new(CheckState.Warning, prefix + "Abdeckung im Gerät – nicht bestätigt.", number, $"Quelle: {insert.CompatibilitySource ?? "unbekannt"}"));
            }

            return;
        }

        if (field.CoverArticleNumber is null)
        {
            issues.Add(new(CheckState.Error, prefix + $"zu {insert.Type} fehlt die Abdeckung.", number));
            return;
        }

        if (cover is null || cover.Kind != ArticleKind.Cover)
        {
            issues.Add(new(CheckState.Error, prefix + $"die Abdeckung {field.CoverArticleNumber} ist nicht im Katalog.", number));
            return;
        }

        if (!cover.FitsInserts.Contains(insert.ArticleNumber, StringComparer.OrdinalIgnoreCase))
        {
            issues.Add(new(CheckState.Error, prefix + $"{cover.Type} passt nicht auf {insert.Type}.", number));
            return;
        }

        CheckDesignLine(cover, frame, prefix, number, issues);
        if (!cover.CompatibilityConfirmed)
        {
            issues.Add(new(CheckState.Warning, prefix + "Kompatibilität nicht bestätigt.", number, $"Quelle: {cover.CompatibilitySource ?? "unbekannt"}"));
        }
    }

    private static void CheckDesignLine(Article visible, Article? frame, string prefix, int number, List<CheckIssue> issues)
    {
        if (!SameDesignLine(frame, visible))
        {
            issues.Add(new(CheckState.Error, prefix + $"{visible.Type} ({visible.DesignLine}) gehört nicht zur Serie des Rahmens ({frame!.DesignLine}).", number));
        }
    }
}
