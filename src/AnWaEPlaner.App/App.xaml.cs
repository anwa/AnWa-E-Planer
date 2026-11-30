using System.Globalization;
using System.Text.Json;
using System.Windows;
using System.Windows.Markup;

using AnWaEPlaner.Core;
using AnWaEPlaner.Core.Logging;
using AnWaEPlaner.Core.Services;
using AnWaEPlaner.Services;
using AnWaEPlaner.Windows;

using AnWaSoft.Design.Wpf.Theming;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AnWaEPlaner;

public partial class App : Application
{
    private IHost? _host;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        HostApplicationBuilder builder = Host.CreateApplicationBuilder();

        // Application defaults from appsettings.json next to the executable; it is never written at runtime.
        builder.Configuration
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
            .AddEnvironmentVariables();

        var jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        };

        // Logging: structured JSONL files in %LOCALAPPDATA%\AnWa-E-Planer\logs
        builder.Logging.ClearProviders();
        builder.Logging.AddConfiguration(builder.Configuration.GetSection("Logging"));
        builder.Logging.AddDebug();
        builder.Services.AddSingleton(jsonOptions);
        builder.Services.AddSingleton<ILogFilePathProvider, LogFilePathProvider>();
        builder.Services.AddSingleton<ILoggerProvider, JsonFileLoggerProvider>();

        builder.Services.AddSingleton<IUserDataLocation, UserDataLocation>();
        builder.Services.AddSingleton<ISettingsService, SettingsService>();
        builder.Services.AddSingleton<ThemeService>();
        builder.Services.AddTransient<MainWindow>();

        _host = builder.Build();

        // Language and number format (default: the Windows display language), before any window.
        AppSettings settings = _host.Services.GetRequiredService<ISettingsService>().Load();
        L.SetLanguage(settings.Language ?? (CultureInfo.InstalledUICulture.TwoLetterISOLanguageName == L.German ? L.German : L.English));
        CultureInfo culture = L.Culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        Thread.CurrentThread.CurrentCulture = culture;
        Thread.CurrentThread.CurrentUICulture = culture;
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(culture.IetfLanguageTag)));
        UiTranslator.Register();

        // Apply the saved theme before the first window is shown.
        _host.Services.GetRequiredService<ThemeService>().Apply(ThemeMapping.ToPreference(settings.Theme));

        _host.Services.GetRequiredService<ILogger<App>>().LogInformation("AnWa-E-Planer started. Version {Version}", AppVersion.Current);

        var main = _host.Services.GetRequiredService<MainWindow>();
        MainWindow = main;
        main.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Dispose();
        base.OnExit(e);
    }
}
