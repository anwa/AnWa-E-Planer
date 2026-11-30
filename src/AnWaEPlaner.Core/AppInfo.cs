using System.Reflection;
using System.Text;

namespace AnWaEPlaner.Core;

/// <summary>Product and author information shown in the About window.</summary>
public static class AppInfo
{
    public const string Product = "AnWa-E-Planer";
    public const string Author = "Andreas Wansner";
    public const string Email = "andreas@anwa-soft.de";

    /// <summary>Copyright line from the assembly (the year of the build).</summary>
    public static string Copyright(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        return assembly.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? $"© {Author}";
    }

    /// <summary>Build information written by the build (<c>SourceCommit</c>, <c>BuildDate</c>), or null.</summary>
    public static string? BuildInfo(Assembly assembly, string key)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        string? value = assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == key)?.Value;
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}

/// <summary>A section of the About window: heading and lines.</summary>
public sealed record AboutSection(string Heading, IReadOnlyList<string> Lines);

/// <summary>Values of the running installation that the About window shows.</summary>
public sealed record AboutFacts(
    string Version,
    string? Commit,
    string? BuildDate,
    string Framework,
    string OperatingSystem,
    string MaterialDesignVersion,
    string InstallationFolder,
    string SettingsFile,
    string LogFolder,
    string Copyright);

/// <summary>Contents of the About window.</summary>
public static class AboutContent
{
    public static string Title(AboutFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return $"{AppInfo.Product} {facts.Version}";
    }

    public static IReadOnlyList<AboutSection> Sections(AboutFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return
        [
            new(L.T("Version"), [
                Title(facts),
                L.F($"Build: {facts.BuildDate ?? L.T("unknown")}") + (facts.Commit is null ? string.Empty : L.F($" · commit {facts.Commit}")),
            ]),
            new(L.T("Runtime"), [
                facts.Framework,
                L.F($"MaterialDesignThemes {facts.MaterialDesignVersion}"),
                facts.OperatingSystem,
            ]),
            new(L.T("Installation"), [facts.InstallationFolder]),
            new(L.T("Data"), [
                L.F($"Settings: {facts.SettingsFile}"),
                L.F($"Logs: {facts.LogFolder}"),
            ]),
            new(L.T("Contact"), [L.F($"Author: {AppInfo.Author}"), L.F($"Email: {AppInfo.Email}")]),
        ];
    }

    /// <summary>All texts as plain text for the clipboard.</summary>
    public static string ToText(AboutFacts facts)
    {
        var text = new StringBuilder(Title(facts)).AppendLine().AppendLine();
        foreach (AboutSection section in Sections(facts))
        {
            text.AppendLine(section.Heading);
            foreach (string line in section.Lines)
            {
                text.Append("  ").AppendLine(line);
            }

            text.AppendLine();
        }

        return text.Append(facts.Copyright).ToString();
    }
}
