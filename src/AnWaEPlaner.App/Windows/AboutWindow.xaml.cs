using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;

using AnWaEPlaner.Core;
using AnWaEPlaner.Core.Logging;
using AnWaEPlaner.Core.Services;

using AnWaSoft.Design.Wpf.Controls;

namespace AnWaEPlaner.Windows;

public partial class AboutWindow : ChromeWindow
{
    private readonly AboutFacts _facts;

    public AboutWindow(ISettingsService settings, ILogFilePathProvider logPaths)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(logPaths);
        InitializeComponent();

        Assembly app = typeof(AboutWindow).Assembly;
        _facts = new AboutFacts(
            Version: AppVersion.Current,
            Commit: AppInfo.BuildInfo(app, "SourceCommit"),
            BuildDate: AppInfo.BuildInfo(app, "BuildDate"),
            Framework: RuntimeInformation.FrameworkDescription,
            OperatingSystem: $"{RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})",
            MaterialDesignVersion: typeof(MaterialDesignThemes.Wpf.PackIcon).Assembly.GetName().Version?.ToString(3) ?? "unbekannt",
            InstallationFolder: AppContext.BaseDirectory.TrimEnd('\\'),
            SettingsFile: settings.SettingsFilePath,
            LogFolder: Path.GetDirectoryName(logPaths.GetCurrentLogFilePath()) ?? string.Empty,
            Copyright: AppInfo.Copyright(app));

        TitleText.Text = AboutContent.Title(_facts);
        SectionList.ItemsSource = AboutContent.Sections(_facts);
        CopyrightText.Text = _facts.Copyright;
    }

    private void OnCopyClick(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(AboutContent.ToText(_facts));
            CopiedText.Text = "In die Zwischenablage kopiert.";
        }
        catch (COMException)
        {
            CopiedText.Text = "Die Zwischenablage ist belegt; bitte erneut versuchen.";
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
