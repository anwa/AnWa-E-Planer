using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;

using AnWaSoft.Design.Wpf.Controls;
using AnWaSoft.Design.Wpf.Status;

namespace AnWaEPlaner.Services;

/// <summary>
/// Opens the manual that comes with the program in the browser. The browser stays usable beside the dialogs of the
/// application, which block its other windows.
/// </summary>
public static class ManualService
{
    /// <summary>Makes F1 open the manual in every window, also in dialogs and before a project is open.</summary>
    public static void Register()
        => CommandManager.RegisterClassCommandBinding(typeof(Window), new CommandBinding(ApplicationCommands.Help, (sender, _) => Open((Window)sender)));

    public static void Open(Window owner)
    {
        string page = Path.Combine(AppContext.BaseDirectory, "Manual", "manual.de.html");
        try
        {
            Process.Start(new ProcessStartInfo(page) { UseShellExecute = true })?.Dispose();
        }
        catch (Exception ex) when (ex is Win32Exception or FileNotFoundException)
        {
            MessageDialog.Show(owner, $"Das Handbuch konnte nicht geöffnet werden:\n{page}\n\n{ex.Message}", "Handbuch", StatusKind.Error);
        }
    }
}
