using System.Text.RegularExpressions;

using AnWaEPlaner.ManualBuilder;

namespace AnWaEPlaner.Core.Tests;

public sealed partial class ManualTests
{
    private static readonly string s_root = RepositoryRoot();
    private static readonly string s_folder = Path.Combine(s_root, "docs", "manual");

    [Fact]
    public void Page_is_current()
    {
        string page = File.ReadAllText(Path.Combine(s_folder, ManualPage.PageFile)).ReplaceLineEndings("\n");
        Assert.Equal(ManualPage.Create(Read("de")), page);
    }

    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    public void Links_and_pictures_exist(string language)
    {
        string page = ManualPage.Create(Read(language));
        string[] ids = [.. Ids().Matches(page).Select(m => m.Groups[1].Value)];
        string[] images = [.. Images().Matches(page).Select(m => m.Groups[1].Value)];

        Assert.All(Anchors().Matches(page).Select(m => Uri.UnescapeDataString(m.Groups[1].Value)), anchor => Assert.Contains(anchor, ids));
        Assert.NotEmpty(images);
        Assert.All(images, image => Assert.True(File.Exists(Path.Combine(s_folder, image)), image));
    }

    /// <summary>Both languages have the same chapters, pictures and labels of the application.</summary>
    [Fact]
    public void Both_languages_describe_the_same()
    {
        string german = Read("de");
        string english = Read("en");

        Assert.Equal(Headings().Count(german), Headings().Count(english));
        Assert.Equal(Images().Matches(ManualPage.Create(german)).Select(m => m.Groups[1].Value), Images().Matches(ManualPage.Create(english)).Select(m => m.Groups[1].Value));
        Assert.Equal(Labels(german).Order(StringComparer.Ordinal), Labels(english).Order(StringComparer.Ordinal));
    }

    /// <summary>The manual names functions in bold. They must be called the same in the application.</summary>
    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    public void Bold_names_exist_in_the_application(string language)
    {
        string application = string.Concat(new[] { "AnWaEPlaner.App", "AnWaEPlaner.Core" }
            .SelectMany(p => Directory.EnumerateFiles(Path.Combine(s_root, "src", p), "*.*", SearchOption.AllDirectories))
            .Where(f => f.EndsWith(".xaml", StringComparison.Ordinal) || f.EndsWith(".cs", StringComparison.Ordinal))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Select(File.ReadAllText));

        // A label starts a text of the application; hints often go on with an explanation.
        Assert.All(Labels(Read(language)), name => Assert.Contains($"\"{name}", application, StringComparison.Ordinal));
    }

    /// <summary>The names in bold; words in bold with a colon only introduce a paragraph.</summary>
    private static HashSet<string> Labels(string manual) =>
        [.. Bold().Matches(manual).Select(m => m.Groups[1].Value).Where(name => !name.EndsWith(':'))];

    private static string Read(string language) => File.ReadAllText(Path.Combine(s_folder, $"manual.{language}.md")).ReplaceLineEndings("\n");

    private static string RepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AnWaEPlaner.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    [GeneratedRegex("id=\"([^\"]+)\"")]
    private static partial Regex Ids();

    [GeneratedRegex("href=\"#([^\"]+)\"")]
    private static partial Regex Anchors();

    [GeneratedRegex("<img src=\"([^\"]+)\"")]
    private static partial Regex Images();

    [GeneratedRegex(@"\*\*([^*]+)\*\*")]
    private static partial Regex Bold();

    [GeneratedRegex("^#+ ", RegexOptions.Multiline)]
    private static partial Regex Headings();
}
