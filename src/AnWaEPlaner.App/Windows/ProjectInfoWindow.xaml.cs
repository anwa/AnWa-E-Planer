using System.Windows;

using AnWaSoft.Design.Wpf.Controls;
using AnWaSoft.Design.Wpf.Status;

namespace AnWaEPlaner.Windows;

/// <summary>Name, address and notes of a project, for a new project or to change an existing one.</summary>
public partial class ProjectInfoWindow : ChromeWindow
{
    public ProjectInfoWindow(string title, string? name, string? address, string? notes, bool isNew)
    {
        InitializeComponent();
        Title = title;
        OkButton.Content = isNew ? "Anlegen" : "Übernehmen";
        NameBox.Text = name ?? string.Empty;
        AddressBox.Text = address ?? string.Empty;
        NotesBox.Text = notes ?? string.Empty;
        Loaded += (_, _) =>
        {
            NameBox.Focus();
            NameBox.SelectAll();
        };
    }

    public string ProjectName => NameBox.Text.Trim();

    public string? Address => Optional(AddressBox.Text);

    public string? Notes => Optional(NotesBox.Text);

    private void OnOkClick(object sender, RoutedEventArgs e)
    {
        if (ProjectName.Length == 0)
        {
            MessageDialog.Show(this, "Bitte einen Projektnamen eingeben.", Title, StatusKind.Warning);
            NameBox.Focus();
            return;
        }

        DialogResult = true;
    }

    private static string? Optional(string text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
