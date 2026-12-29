using System.Globalization;
using System.Text.Json;
using System.Windows;
using System.Windows.Markup;

using AnWaEPlaner.Core;
using AnWaEPlaner.Core.Catalog;
using AnWaEPlaner.Core.Logging;
using AnWaEPlaner.Core.Planning;
using AnWaEPlaner.Core.Projects;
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
        ManualService.Register();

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
        builder.Services.AddSingleton<ICatalogLocation, CatalogLocation>();
        builder.Services.AddSingleton<ICatalogStore, CatalogStore>();
        builder.Services.AddSingleton<IProjectService, ProjectService>();
        builder.Services.AddSingleton<IMinimumEquipmentStore, MinimumEquipmentStore>();
        builder.Services.AddSingleton<ICableTableStore, CableTableStore>();
        builder.Services.AddSingleton<DataTransfer>();
        builder.Services.AddSingleton<ThemeService>();
        builder.Services.AddTransient<MainWindow>();

        _host = builder.Build();

        // The user interface is German only; numbers, prices and dates use de-DE, before any window.
        AppSettings settings = _host.Services.GetRequiredService<ISettingsService>().Load();
        CultureInfo culture = CultureInfo.GetCultureInfo("de-DE");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        Thread.CurrentThread.CurrentCulture = culture;
        Thread.CurrentThread.CurrentUICulture = culture;
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(culture.IetfLanguageTag)));

        // Apply the saved theme before the first window is shown.
        _host.Services.GetRequiredService<ThemeService>().Apply(ThemeMapping.ToPreference(settings.Theme));

        // The catalog is loaded before the main window; problems are shown by the main window.
        _host.Services.GetRequiredService<ICatalogStore>().Load();
        _host.Services.GetRequiredService<IMinimumEquipmentStore>().Load();
        _host.Services.GetRequiredService<ICableTableStore>().Load();

        _host.Services.GetRequiredService<ILogger<App>>().LogInformation("AnWa-E-Planer started. Version {Version}", AppVersion.Current);

        // The project dialog comes first; closing it ends the application.
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        if (StartProjectWindow.Choose(null, _host.Services.GetRequiredService<IProjectService>(), _host.Services.GetRequiredService<ISettingsService>(),
                _host.Services.GetRequiredService<ILogger<App>>(), ShowDataTransfer) is not { } chosen)
        {
            Shutdown();
            return;
        }

        var main = _host.Services.GetRequiredService<MainWindow>();
        main.OpenProject(chosen.Path, chosen.Project);
        MainWindow = main;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        main.Show();
    }

    /// <summary>Shows the export and import of the data; true when data were imported.</summary>
    internal bool ShowDataTransfer(Window owner)
    {
        IServiceProvider services = _host!.Services;
        var window = new DataTransferWindow(services.GetRequiredService<DataTransfer>(), services.GetRequiredService<ICatalogStore>(),
            services.GetRequiredService<IMinimumEquipmentStore>(), services.GetRequiredService<ICableTableStore>(), services.GetRequiredService<ILogger<App>>())
        {
            Owner = owner,
        };
        window.ShowDialog();
        return window.Imported;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Dispose();
        base.OnExit(e);
    }
}
