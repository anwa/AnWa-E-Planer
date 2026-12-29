using Markdig;

namespace AnWaEPlaner.ManualBuilder;

/// <summary>
/// Turns the German manual from Markdown into the page that the application opens. The user interface is German only, so
/// the English manual is not turned into a page.
/// </summary>
public static class ManualPage
{
    public const string SourceFile = "manual.de.md";
    public const string PageFile = "manual.de.html";

    private const string Style = """
        :root{color-scheme:light dark;--text:#22252b;--back:#fff;--line:#d5d9e0;--soft:#f2f4fa;--link:#3f51b5}
        @media (prefers-color-scheme:dark){:root{--text:#e6e8ec;--back:#1e1f22;--line:#44474e;--soft:#2a2c31;--link:#9fa8da}}
        body{font:16px/1.6 "Segoe UI",sans-serif;color:var(--text);background:var(--back);max-width:860px;margin:0 auto;padding:32px 24px 80px}
        h1,h2,h3{line-height:1.25}h2{margin-top:2.2em;padding-bottom:.3em;border-bottom:1px solid var(--line)}
        a{color:var(--link)}img{max-width:100%;border:1px solid var(--line);border-radius:6px}
        blockquote{margin:1.2em 0;padding:.2em 1.2em;background:var(--soft);border-left:4px solid var(--link);border-radius:4px}
        table{border-collapse:collapse;width:100%;margin:1.2em 0}th,td{text-align:left;vertical-align:top;padding:.5em .7em;border:1px solid var(--line)}
        code{background:var(--soft);padding:.1em .3em;border-radius:3px}
        """;

    // The anchors keep their umlauts, as on GitHub.
    private static readonly MarkdownPipeline s_pipeline = new MarkdownPipelineBuilder()
        .UsePipeTables().UseAutoIdentifiers(Markdig.Extensions.AutoIdentifiers.AutoIdentifierOptions.GitHub).Build();

    public static string Create(string markdown)
    {
        ArgumentNullException.ThrowIfNull(markdown);
        string text = markdown.ReplaceLineEndings("\n");
        string title = text.Split('\n')[0].TrimStart('#', ' ');
        string page = $"""
            <!DOCTYPE html>
            <html lang="de">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>{title}</title>
            <style>
            {Style}
            </style>
            </head>
            <body>
            <!-- Written by AnWaEPlaner.ManualBuilder from {SourceFile}. Change that file. -->
            {Markdown.ToHtml(text, s_pipeline)}</body>
            </html>

            """;
        return page.ReplaceLineEndings("\n");
    }
}
