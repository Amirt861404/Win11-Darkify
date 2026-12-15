using System.Diagnostics;
using System.Windows;

namespace Darkify.App;

public partial class FloatingDockWindow : Window
{
    private readonly Window _owner;

    public FloatingDockWindow(Window owner)
    {
        InitializeComponent();
        _owner = owner;
        var area = SystemParameters.WorkArea;
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Bottom - Height - 18;
    }

    private static void Launch(string target)
    {
        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not open {target}.\n{ex.Message}",
                "Win11 Darkify", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void StartButton_Click(object sender, RoutedEventArgs e) => Launch("explorer.exe");
    private void FilesButton_Click(object sender, RoutedEventArgs e) => Launch("explorer.exe");
    private void SettingsButton_Click(object sender, RoutedEventArgs e) => Launch("ms-settings:");
    
    private void DarkifyButton_Click(object sender, RoutedEventArgs e)
    {
        _owner.Show();
        _owner.Activate();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
