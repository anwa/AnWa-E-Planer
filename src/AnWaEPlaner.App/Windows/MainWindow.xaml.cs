using System.Windows;

using AnWaEPlaner.Core;
using AnWaEPlaner.Core.Logging;
using AnWaEPlaner.Core.Services;
using AnWaEPlaner.Services;

using AnWaSoft.Design.Wpf.Controls;
using AnWaSoft.Design.Wpf.Theming;

using Microsoft.Extensions.Logging;

namespace AnWaEPlaner.Windows;

public partial class MainWindow : ChromeWindow
{
    private readonly ILogger<MainWindow> _logger;
    private readonly ISettingsService _settings;
    private readonly ILogFilePathProvider _logPaths;
    private readonly ThemeService _theme;

    public MainWindow(ILogger<MainWindow> logger, ISettingsService settings, ILogFilePathProvider logPaths, ThemeService theme)
    {
        _logger = logger;
        _settings = settings;
        _logPaths = logPaths;
        _theme = theme;

        InitializeComponent();
        Subtitle = AppVersion.Current;

        _theme.EffectiveThemeChanged += OnEffectiveThemeChanged;
        Closed += (_, _) => _theme.EffectiveThemeChanged -= OnEffectiveThemeChanged;
        UpdateThemeButton();
    }

    private void OnThemeClick(object sender, RoutedEventArgs e)
    {
        ThemePreference next = ThemeService.Next(_theme.Preference);
        _theme.Apply(next);

        AppSettings settings = _settings.Load();
        settings.Theme = ThemeMapping.ToAppTheme(next);
        if (!_settings.Save(settings))
        {
            _logger.LogWarning("The theme could not be saved.");
        }

        UpdateThemeButton();
    }

    private void OnEffectiveThemeChanged(object? sender, bool dark) => UpdateThemeButton();

    private void UpdateThemeButton()
    {
        ThemeIcon.Kind = ThemeService.IconFor(_theme.Preference);
        ThemeButton.ToolTip = _theme.Preference switch
        {
            ThemePreference.Light => L.T("Theme: light (click for dark)"),
            ThemePreference.Dark => L.T("Theme: dark (click for system)"),
            _ => L.F($"Theme: system, currently {(_theme.IsDark ? L.T("dark") : L.T("light"))} (click for light)"),
        };
    }

    private void OnAboutClick(object sender, RoutedEventArgs e)
    {
        var about = new AboutWindow(_settings, _logPaths) { Owner = this };
        about.ShowDialog();
    }
}
