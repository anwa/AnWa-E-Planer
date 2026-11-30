using AnWaEPlaner.Core.Services;

using Microsoft.Extensions.Logging.Abstractions;

namespace AnWaEPlaner.Core.Tests;

public sealed class SettingsServiceTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "AnWaEPlaner.Tests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void Missing_file_gives_the_defaults()
    {
        AppSettings settings = CreateService().Load();

        Assert.Null(settings.Language);
        Assert.Equal(AppTheme.System, settings.Theme);
    }

    [Fact]
    public void Saved_settings_are_loaded_again_and_no_temporary_file_remains()
    {
        SettingsService service = CreateService();

        Assert.True(service.Save(new AppSettings { Language = "de", Theme = AppTheme.Dark }));
        AppSettings loaded = service.Load();

        Assert.Equal("de", loaded.Language);
        Assert.Equal(AppTheme.Dark, loaded.Theme);
        Assert.Equal([service.SettingsFilePath], Directory.GetFiles(_folder));
    }

    [Fact]
    public void Unreadable_file_gives_the_defaults()
    {
        SettingsService service = CreateService();
        Directory.CreateDirectory(_folder);
        File.WriteAllText(service.SettingsFilePath, "{ not json");

        Assert.Equal(AppTheme.System, service.Load().Theme);
    }

    private SettingsService CreateService() => new(NullLogger<SettingsService>.Instance, new FixedLocation(_folder));

    private sealed class FixedLocation(string path) : IUserDataLocation
    {
        public string DirectoryPath { get; } = path;
    }
}
