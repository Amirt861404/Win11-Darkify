using Microsoft.Win32;
using System.Windows;

namespace Darkify.App;

public partial class MainWindow : Window
{
    private bool _isPersian;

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

        string version = $"{productName} · {displayVersion}";
        string architecture = Environment.Is64BitOperatingSystem ? "64-bit" : "32-bit";
        double memoryGb = GetInstalledMemoryGb();

        OsLabel.Text = _isPersian ? $"سیستم‌عامل: {version}" : $"Operating system: {version}";
        ArchitectureLabel.Text = _isPersian ? $"معماری: {architecture}" : $"Architecture: {architecture}";
        MemoryLabel.Text = _isPersian ? $"حافظه نصب‌شده: حدود {memoryGb:0.#} GB" : $"Installed memory: about {memoryGb:0.#} GB";
        SystemStatus.Text = _isPersian ? "اسکن اولیه با موفقیت انجام شد." : "Initial scan completed successfully.";
    }

    private void RestoreButton_Click(object sender, RoutedEventArgs e)
    {
        string message = _isPersian
            ? "در نسخه اولیه هیچ تغییری در سیستم اعمال نشده است؛ بنابراین چیزی برای بازگردانی وجود ندارد."
            : "This preview has not changed your system, so there is nothing to restore yet.";

        MessageBox.Show(message, "Win11 Darkify", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void LanguageButton_Click(object sender, RoutedEventArgs e)
    {
        _isPersian = !_isPersian;
        ApplyLanguage();
    }

    private void ApplyLanguage()
    {
        Title = "Win11 Darkify";
        LanguageButton.Content = _isPersian ? "English" : "فارسی";
        TitleText.Text = "Win11 Darkify";
        SubtitleText.Text = _isPersian ? "میزکار ویندوز، با ظاهری تیره و مدرن." : "A calmer, darker Windows desktop.";
        WelcomeText.Text = _isPersian ? "میزکار خودت را دوباره طراحی کن." : "Your desktop, thoughtfully redesigned.";
        WelcomeDescription.Text = _isPersian
            ? "تغییرات ظاهری را از یک جا پیش‌نمایش و مدیریت کن. هر تغییر سیستمی به تأیید تو نیاز دارد."
            : "Preview and manage Windows appearance changes from one place. System changes will require your confirmation.";
        ScanButton.Content = _isPersian ? "بررسی این رایانه" : "Scan this PC";
        RestoreButton.Content = _isPersian ? "بازیابی و ایمنی" : "Restore & safety";
        SystemHeading.Text = _isPersian ? "نمای کلی سیستم" : "System overview";
        ModulesHeading.Text = _isPersian ? "ماژول‌های شخصی‌سازی" : "Customization modules";
        TaskbarText.Text = _isPersian ? "تسک‌بار شناور" : "Floating taskbar";
        TaskbarDescription.Text = _isPersian ? "ماژول برنامه‌ریزی‌شده · پیش از اعمال، سازگاری بررسی می‌شود." : "Planned module · review compatibility before applying.";
        GlassText.Text = _isPersian ? "تم شیشه‌ای تیره" : "Dark Glass theme";
        GlassDescription.Text = _isPersian ? "ماژول برنامه‌ریزی‌شده · ابتدا پیش‌نمایش تم آماده می‌شود." : "Planned module · theme preview comes first.";
        RestoreInfo.Text = _isPersian ? "ایمنی در اولویت" : "Safety first";
        RestoreDescription.Text = _isPersian
            ? "این نسخه اولیه هیچ تغییری در رجیستری یا فایل‌های سیستمی ایجاد نمی‌کند."
            : "No registry or system-file changes are made by this initial preview.";
        FooterText.Text = _isPersian
            ? "Win11 Darkify · نسخه پیش‌نمایش · شخصی‌سازی ظاهر ویندوز، نه ارتقای سیستم‌عامل"
            : "Win11 Darkify · Preview build · Windows appearance customization, not an OS upgrade";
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

    private static double GetInstalledMemoryGb()
    {
        // Avoids extra dependencies; this is a safe estimate based on GC's available memory.
        // The value is process-visible memory, so label it as an estimate.
        return Math.Round(GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1024d / 1024d / 1024d, 1);
    }
}
