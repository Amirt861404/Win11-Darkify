using System.Diagnostics;
using System.Windows;
using System.Windows.Media.Animation;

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

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        var entrance = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(240))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        var rise = new DoubleAnimation(18, 0, TimeSpan.FromMilliseconds(300))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        BeginAnimation(OpacityProperty, entrance);
        (DockSurface.RenderTransform as System.Windows.Media.TranslateTransform)?.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty, rise);
    }

    private static void Launch(string target, string? arguments = null)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = target,
                Arguments = arguments ?? string.Empty,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not open {target}.\n{ex.Message}",
                "Win11 Darkify", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void StartButton_Click(object sender, RoutedEventArgs e) =>
        Launch("explorer.exe", "shell:AppsFolder");

    private void FilesButton_Click(object sender, RoutedEventArgs e) =>
        Launch("explorer.exe", "shell:MyComputerFolder");

    private void SettingsButton_Click(object sender, RoutedEventArgs e) => Launch("ms-settings:");

    private void DarkifyButton_Click(object sender, RoutedEventArgs e)
    {
        _owner.Show();
        _owner.Activate();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
