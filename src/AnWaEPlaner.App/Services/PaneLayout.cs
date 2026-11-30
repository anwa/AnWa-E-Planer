using System.Globalization;
using System.Windows;
using System.Windows.Controls;

using AnWaEPlaner.Core.Services;

namespace AnWaEPlaner.Services;

/// <summary>
/// Remembers the widths of resizable panes. The panes are star-sized grid columns separated by
/// <see cref="GridSplitter"/>s, so they always share the window width; their actual widths are saved when the window
/// closes and applied as proportions when it opens again.
/// </summary>
public static class PaneLayout
{
    /// <summary>Applies the saved proportions of the columns and saves them again when the window closes.</summary>
    public static void Attach(Window window, ISettingsService settings, string key, params ColumnDefinition[] columns)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(columns);
        Dictionary<string, double> saved = settings.Load().PaneWidths;
        double[] widths = [.. columns.Select((_, i) => saved.TryGetValue(Key(key, i), out double width) ? width : double.NaN)];
        if (widths.All(w => double.IsFinite(w) && w > 0))
        {
            for (int i = 0; i < columns.Length; i++)
            {
                columns[i].Width = new GridLength(widths[i], GridUnitType.Star);
            }
        }

        window.Closing += (_, _) =>
        {
            double[] actual = [.. columns.Select(c => c.ActualWidth)];
            if (actual.Any(w => !double.IsFinite(w) || w <= 0))
            {
                return;
            }

            AppSettings current = settings.Load();
            bool changed = false;
            for (int i = 0; i < columns.Length; i++)
            {
                double width = Math.Round(actual[i]);
                if (!current.PaneWidths.TryGetValue(Key(key, i), out double old) || Math.Abs(old - width) >= 1)
                {
                    current.PaneWidths[Key(key, i)] = width;
                    changed = true;
                }
            }

            if (changed)
            {
                settings.Save(current);
            }
        };
    }

    private static string Key(string key, int index) => $"{key}.{index.ToString(CultureInfo.InvariantCulture)}";
}
