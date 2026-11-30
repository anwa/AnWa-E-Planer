using System.Globalization;
using System.Text.RegularExpressions;

using AnWaEPlaner.Core.Localization;

namespace AnWaEPlaner.Core.Tests;

/// <summary>The language switch changes a static state; these tests do not run in parallel with others.</summary>
[CollectionDefinition(nameof(LanguageCollection), DisableParallelization = true)]
public sealed class LanguageCollection;

/// <summary>The German texts and the formatting of translated texts.</summary>
[Collection(nameof(LanguageCollection))]
public sealed partial class LocalizationTests
{
    // Number and alignment of a placeholder; the format may differ (dates are written differently in German).
    [GeneratedRegex(@"\{\d+(,-?\d+)?(?=[:}])")]
    private static partial Regex Placeholder();

    [Fact]
    public void Every_German_text_has_the_placeholders_of_its_English_text()
    {
        Assert.NotEmpty(L.GermanTexts);
        foreach ((string english, string german) in L.GermanTexts)
        {
            string[] expected = [.. Placeholder().Matches(english).Select(m => m.Value).Order(StringComparer.Ordinal)];
            string[] actual = [.. Placeholder().Matches(german).Select(m => m.Value).Order(StringComparer.Ordinal)];
            Assert.True(expected.SequenceEqual(actual), $"\"{english}\" → \"{german}\"");
            Assert.False(string.IsNullOrWhiteSpace(german), english);
        }
    }

    [Fact]
    public void German_texts_use_real_umlauts()
    {
        Assert.Contains(L.GermanTexts.Values, text => text.Contains('ö', StringComparison.Ordinal));
        Assert.DoesNotContain(L.GermanTexts.Values, text => text.Contains("Ueber", StringComparison.Ordinal) || text.Contains("geoeffnet", StringComparison.Ordinal));
    }

    [Fact]
    public void Interpolated_texts_keep_formats_and_braces()
    {
        double current = 16.5;
        int count = 3;

        Assert.Equal(string.Format(CultureInfo.CurrentCulture, "{0} circuits", count), L.F($"{count} circuits"));
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, "x {{ {0:F2} A }}", current), L.F($"x {{ {current:F2} A }}"));
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, "[{0,5}]", count), L.F($"[{count,5}]"));
    }

    [Fact]
    public void Unknown_language_and_missing_texts_fall_back_to_English()
    {
        try
        {
            L.SetLanguage("fr");
            Assert.Equal(L.English, L.Language);
            L.SetLanguage(L.German);
            Assert.Equal("Some text without translation", L.T("Some text without translation"));
            Assert.Equal("Kein Projekt geöffnet", L.T("No project open"));
            Assert.Equal("de-DE", L.Culture.Name);
        }
        finally
        {
            L.SetLanguage(L.English);
        }
    }
}
