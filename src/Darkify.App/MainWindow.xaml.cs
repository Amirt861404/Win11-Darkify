using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;

namespace Darkify.App;

public partial class MainWindow : Window
{
    private bool _isPersian;
    private bool _darkPreview;
    private FloatingDockWindow? _dockWindow;

    public MainWindow()
    {
        InitializeComponent();
        ApplyLanguage();
    }

    private void ScanButton_Click(object sender, RoutedEventArgs e)
    {
        string productName = ReadRegistryValue(
            Registry.LocalMachine,
            @"SOFTWARE\Microsoft\Windows NT\CurrentVersion",
            "ProductName") ?? "Windows (unknown edition)";

        string displayVersion = ReadRegistryValue(
            Registry.LocalMachine,
            @"SOFTWARE\Microsoft\Windows NT\CurrentVersion",
            "DisplayVersion") ?? "Unknown version";

        string build = ReadRegistryValue(
            Registry.LocalMachine,
            @"SOFTWARE\Microsoft\Windows NT\CurrentVersion",
            "CurrentBuildNumber") ?? "Unknown";

        string architecture = Environment.Is64BitOperatingSystem ? "64-bit" : "32-bit";
        double memoryGb = GetInstalledRamGb();
        string gpu = GetGraphicsAdapters();

        OsLabel.Text = _isPersian
            ? $"سیستم‌عامل: {productName} · نسخه {displayVersion} · بیلد {build}"
            : $"Operating system: {productName} · {displayVersion} · Build {build}";
        ArchitectureLabel.Text = _isPersian ? $"معماری: {architecture}" : $"Architecture: {architecture}";
        MemoryLabel.Text = _isPersian ? $"رم نصب‌شده: {memoryGb:0.0} گیگابایت" : $"Installed RAM: {memoryGb:0.0} GB";
        GpuLabel.Text = _isPersian ? $"کارت گرافیک: {gpu}" : $"Graphics: {gpu}";
        SystemStatus.Text = _isPersian ? "بررسی مشخصات سیستم کامل شد." : "System scan completed.";
    }

    private void DockButton_Click(object sender, RoutedEventArgs e)
    {
        if (_dockWindow is { IsVisible: true })
        {
            _dockWindow.Activate();
            return;
        }

        _dockWindow = new FloatingDockWindow(this);
        _dockWindow.Closed += (_, _) => _dockWindow = null;
        _dockWindow.Show();
        SystemStatus.Text = _isPersian
            ? "داک شناور فعال شد؛ تسک‌بار اصلی ویندوز دست‌نخورده باقی می‌ماند."
            : "Floating dock is active; the original Windows taskbar is unchanged.";
    }

    private void ThemeButton_Click(object sender, RoutedEventArgs e)
    {
        _darkPreview = !_darkPreview;
        Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(
            _darkPreview ? "#FF05070B" : "#FF0B0D12"));
        ThemeButton.Content = _isPersian
            ? (_darkPreview ? "بازگشت از پیش‌نمایش" : "پیش‌نمایش Dark Glass")
            : (_darkPreview ? "Exit theme preview" : "Preview Dark Glass");
        SystemStatus.Text = _isPersian
            ? "پیش‌نمایش فقط روی پنجره برنامه اعمال شده است."
            : "Preview is applied to this app window only.";
    }

    private void RestoreButton_Click(object sender, RoutedEventArgs e)
    {
        string message = _isPersian
            ? "این نسخه فقط پیش‌نمایش داخل برنامه را تغییر می‌دهد و تنظیمات ویندوز را دست‌کاری نمی‌کند. بنابراین تغییری در سیستم برای بازگردانی وجود ندارد."
            : "This preview only changes this app window and does not modify Windows settings. There are no system changes to restore.";

        MessageBox.Show(message, "Win11 Darkify", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void LanguageButton_Click(object sender, RoutedEventArgs e)
    {
        _isPersian = !_isPersian;
        ApplyLanguage();
    }

    private void ApplyLanguage()
    {
        LanguageButton.Content = _isPersian ? "English" : "فارسی";
        SubtitleText.Text = _isPersian ? "میزکار ویندوز، با ظاهری مدرن و مطابق سلیقه تو." : "A modern Windows desktop, shaped around you.";
        WelcomeText.Text = _isPersian ? "میزکارت را با دقت بازطراحی کن." : "Your desktop, thoughtfully redesigned.";
        WelcomeDescription.Text = _isPersian
            ? "مشخصات رایانه را بررسی و ظاهر Dark Glass را پیش‌نمایش کن. در این نسخه هیچ تغییری خارج از برنامه اعمال نمی‌شود."
            : "Inspect your PC and preview the Dark Glass look. Nothing is changed outside this app in this preview build.";
        ScanButton.Content = _isPersian ? "بررسی این رایانه" : "Scan this PC";
        ThemeButton.Content = _isPersian ? "پیش‌نمایش Dark Glass" : "Preview Dark Glass";
        DockButton.Content = _isPersian ? "اجرای داک شناور" : "Launch floating dock";
        RestoreButton.Content = _isPersian ? "ایمنی و بازگردانی" : "Safety & restore";
        SystemHeading.Text = _isPersian ? "نمای کلی سیستم" : "System overview";
        ModulesHeading.Text = _isPersian ? "ماژول‌های شخصی‌سازی" : "Customization modules";
        TaskbarText.Text = _isPersian ? "تسک‌بار شناور" : "Floating taskbar";
        TaskbarDescription.Text = _isPersian
            ? "یک لانچر شناور مستقل؛ تسک‌بار اصلی ویندوز را جایگزین نمی‌کند."
            : "Independent floating launcher · Does not replace the Windows taskbar.";
        GlassText.Text = _isPersian ? "تم شیشه‌ای تیره" : "Dark Glass theme";
        GlassDescription.Text = _isPersian
            ? "پیش‌نمایش فقط ظاهر همین برنامه را تغییر می‌دهد؛ پشتیبانی سراسری در دست توسعه است."
            : "Preview changes this app only; system-wide theme support is in development.";
        SafetyHeading.Text = _isPersian ? "ایمنی در اولویت" : "Safety first";
        SafetyDescription.Text = _isPersian
            ? "این نسخه رجیستری، تسک‌بار یا فایل‌های محافظت‌شده ویندوز را تغییر نمی‌دهد."
            : "No registry, taskbar, or protected system-file changes are made by this preview.";
        FooterText.Text = _isPersian
            ? "نسخه پیش‌نمایش · شخصی‌سازی ظاهر، نه ارتقای سیستم‌عامل"
            : "Preview build · Appearance customization, not an operating-system upgrade";
        DockButton.Content = _isPersian ? "اجرای داک شناور" : "Launch floating dock";
        if (SystemStatus.Text == "Run a scan to inspect this PC." || SystemStatus.Text == "برای بررسی رایانه، اسکن را اجرا کن.")
            SystemStatus.Text = _isPersian ? "برای بررسی رایانه، اسکن را اجرا کن." : "Run a scan to inspect this PC.";
    }

    private static string? ReadRegistryValue(RegistryKey root, string subKey, string valueName)
    {
        try
        {
            using RegistryKey? key = root.OpenSubKey(subKey);
            return key?.GetValue(valueName)?.ToString();
        }
        catch
        {
            return null;
        }
    }

    private static double GetInstalledRamGb()
    {
        var status = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
        return GlobalMemoryStatusEx(ref status)
            ? Math.Round(status.TotalPhysical / 1024d / 1024d / 1024d, 1)
            : 0;
    }

    private static string GetGraphicsAdapters()
    {
        const string displayClass = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
        try
        {
            using RegistryKey? root = Registry.LocalMachine.OpenSubKey(displayClass);
            if (root is null) return "Not detected";
            var names = root.GetSubKeyNames()
                .Where(name => name.Length == 4 && name.All(char.IsDigit))
                .Select(name =>
                {
                    using RegistryKey? adapter = root.OpenSubKey(name);
                    return adapter?.GetValue("DriverDesc")?.ToString();
                })
                .Where(name => !string.IsNullOrWhiteSpace(name) &&
                               !name.Contains("Microsoft Basic", StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            return names.Length == 0 ? "Not detected" : string.Join(", ", names);
        }
        catch
        {
            return "Unavailable";
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);
}
