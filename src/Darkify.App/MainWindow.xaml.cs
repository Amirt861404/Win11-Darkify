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
    private bool _taskbarGlassApplied;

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

    private void TaskbarGlassButton_Click(object sender, RoutedEventArgs e)
    {
        if (_taskbarGlassApplied)
        {
            SystemStatus.Text = _isPersian
                ? "افکت شیشه‌ای تسک‌بار هم‌اکنون فعال است."
                : "Taskbar glass is already enabled.";
            return;
        }

        string warning = _isPersian
            ? "این کار افکت شیشه‌ای/محو را روی تسک‌بار اصلی ویندوز فعال می‌کند. برای بازگردانی از «ایمنی و بازگردانی» استفاده کن. ممکن است با بعضی ابزارهای شخصی‌سازی تسک‌بار تداخل داشته باشد. ادامه می‌دهی؟"
            : "This applies a blur/glass effect to the real Windows taskbar. Use Safety & restore to reset the effect. It may conflict with other taskbar customization tools. Continue?";
        if (MessageBox.Show(warning, "Win11 Darkify", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17134))
        {
            MessageBox.Show(_isPersian ? "این افکت به Windows 10 نسخه 1803 یا جدیدتر نیاز دارد." : "This effect requires Windows 10 version 1803 or newer.",
                "Win11 Darkify", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (SetTaskbarAccent(3, unchecked((int)0xCC171D29)))
        {
            _taskbarGlassApplied = true;
            TaskbarGlassButton.IsEnabled = false;
            SystemStatus.Text = _isPersian
                ? "افکت شیشه‌ای روی تسک‌بار اصلی اعمال شد."
                : "Glass effect applied to the real Windows taskbar.";
        }
        else
        {
            int error = Marshal.GetLastWin32Error();
            MessageBox.Show(_isPersian ? $"اعمال افکت ناموفق بود. کد خطا: {error}" : $"Could not apply the taskbar effect. Error: {error}",
                "Win11 Darkify", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private bool SetTaskbarAccent(int state, int gradientColor)
    {
        IntPtr taskbar = FindWindow("Shell_TrayWnd", null);
        if (taskbar == IntPtr.Zero)
            return false;

        var policy = new AccentPolicy
        {
            AccentState = state,
            AccentFlags = 2,
            GradientColor = gradientColor,
            AnimationId = 0
        };

        IntPtr memory = Marshal.AllocHGlobal(Marshal.SizeOf<AccentPolicy>());
        try
        {
            Marshal.StructureToPtr(policy, memory, false);
            var data = new WindowCompositionAttributeData
            {
                Attribute = 19,
                Data = memory,
                SizeOfData = Marshal.SizeOf<AccentPolicy>()
            };
            return SetWindowCompositionAttribute(taskbar, ref data);
        }
        finally
        {
            Marshal.FreeHGlobal(memory);
        }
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
        string warning = _isPersian
            ? "این کار افکت ترکیبی تسک‌بار را به حالت پیش‌فرض ویندوز برمی‌گرداند. اگر از ابزار دیگری برای شخصی‌سازی تسک‌بار استفاده می‌کنی، ممکن است افکت آن هم پاک شود. ادامه می‌دهی؟"
            : "This resets the taskbar composition effect to the Windows default. If another tool customized the taskbar effect, its styling may also be cleared. Continue?";
        if (MessageBox.Show(warning, "Win11 Darkify", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        if (SetTaskbarAccent(0, 0))
        {
            _taskbarGlassApplied = false;
            TaskbarGlassButton.IsEnabled = true;
            SystemStatus.Text = _isPersian
                ? "افکت ترکیبی تسک‌بار به حالت پیش‌فرض ویندوز بازنشانی شد."
                : "Taskbar composition effect was reset to the Windows default.";
        }
        else
        {
            int error = Marshal.GetLastWin32Error();
            MessageBox.Show(_isPersian ? $"بازگردانی ناموفق بود. کد خطا: {error}" : $"Could not reset the taskbar effect. Error: {error}",
                "Win11 Darkify", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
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
        TaskbarGlassButton.Content = _isPersian ? "اعمال افکت شیشه‌ای تسک‌بار" : "Apply taskbar glass";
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

    [StructLayout(LayoutKind.Sequential)]
    private struct AccentPolicy
    {
        public int AccentState;
        public int AccentFlags;
        public int GradientColor;
        public int AnimationId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowCompositionAttributeData
    {
        public int Attribute;
        public IntPtr Data;
        public int SizeOfData;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr FindWindow(string? className, string? windowName);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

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
