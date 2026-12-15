using Microsoft.Win32;
using System.Diagnostics;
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

    private void FolderIconsButton_Click(object sender, RoutedEventArgs e)
    {
        string warning = _isPersian
            ? "این گزینه آیکون پوشه‌های ویندوز را برای حساب کاربری فعلی به سبک Windows 11 تغییر می‌دهد. قبل از تغییر، تنظیمات قبلی ذخیره می‌شوند و با «بازگردانی آیکون‌ها» قابل برگشت‌اند. ادامه می‌دهی؟"
            : "This changes folder icons for the current Windows user to a Windows 11-inspired style. Existing per-user icon settings are backed up first and can be restored with Restore folder icons. Continue?";
        if (MessageBox.Show(warning, "Win11 Darkify", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        RunFolderIconScript("Apply");
    }

    private void RestoreIconsButton_Click(object sender, RoutedEventArgs e)
    {
        string warning = _isPersian
            ? "آیکون پوشه‌ها به تنظیمات قبلی حساب کاربری برمی‌گردد. ادامه می‌دهی؟"
            : "This restores the folder icon settings captured before Win11 Darkify made its changes. Continue?";
        if (MessageBox.Show(warning, "Win11 Darkify", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        RunFolderIconScript("Restore");
    }

    private void RunFolderIconScript(string mode)
    {
        string scriptPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "Set-Win11FolderIcons.ps1");
        if (!System.IO.File.Exists(scriptPath))
        {
            MessageBox.Show(_isPersian ? "فایل ماژول آیکون پیدا نشد. نصب برنامه را بررسی کن." : "The folder icon module was not found. Please check the app installation.",
                "Win11 Darkify", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        try
        {
            var start = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"{scriptPath}\" -Mode {mode}",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using Process process = Process.Start(start) ?? throw new InvalidOperationException("PowerShell could not be started.");
            string output = process.StandardOutput.ReadToEnd();
            string error = process.StandardError.ReadToEnd();
            process.WaitForExit();

            if (process.ExitCode == 0)
            {
                SystemStatus.Text = _isPersian
                    ? (mode == "Apply" ? "آیکون پوشه‌ها اعمال شد؛ نسخه قبلی ذخیره شده است." : "تنظیمات قبلی آیکون پوشه‌ها بازگردانی شد.")
                    : (mode == "Apply" ? "Folder icons applied; the previous settings were backed up." : "Previous folder icon settings restored.");
                if (!string.IsNullOrWhiteSpace(output))
                    MessageBox.Show(output.Trim(), "Win11 Darkify", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                string detail = string.IsNullOrWhiteSpace(error) ? output : error;
                MessageBox.Show(_isPersian ? $"عملیات آیکون‌ها ناموفق بود:\n{detail}" : $"Folder icon operation failed:\n{detail}",
                    "Win11 Darkify", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(_isPersian ? $"اجرای ماژول ناموفق بود:\n{ex.Message}" : $"Could not run the folder icon module:\n{ex.Message}",
                "Win11 Darkify", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }


    private void ExplorerDarkModeButton_Click(object sender, RoutedEventArgs e)
    {
        string warning = _isPersian
            ? "این گزینه حالت تاریک برنامه‌های ویندوز را برای حساب فعلی فعال می‌کند؛ File Explorer و سایر برنامه‌های سازگار ممکن است تیره شوند. مقدار قبلی قبل از تغییر ذخیره می‌شود. برای برگشت از «بازگردانی تم Explorer» استفاده کن. ادامه می‌دهی؟"
            : "This enables Windows app dark mode for the current user. File Explorer and other compatible apps may become dark. The previous value is backed up first and can be restored with Restore Explorer theme. Continue?";
        if (MessageBox.Show(warning, "Win11 Darkify", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763))
        {
            MessageBox.Show(_isPersian ? "حالت تاریک File Explorer به Windows 10 نسخه 1809 یا جدیدتر نیاز دارد." : "File Explorer dark mode requires Windows 10 version 1809 or newer.",
                "Win11 Darkify", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        RunExplorerThemeScript("Apply");
    }

    private void RestoreExplorerThemeButton_Click(object sender, RoutedEventArgs e)
    {
        string warning = _isPersian
            ? "تنظیم حالت تاریک برنامه‌های ویندوز به مقدار ذخیره‌شده‌ی قبلی برمی‌گردد. ادامه می‌دهی؟"
            : "This restores the Windows app theme value saved before Win11 Darkify changed it. Continue?";
        if (MessageBox.Show(warning, "Win11 Darkify", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        RunExplorerThemeScript("Restore");
    }

    private void RunExplorerThemeScript(string mode)
    {
        string scriptPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "Set-ExplorerDarkMode.ps1");
        if (!System.IO.File.Exists(scriptPath))
        {
            MessageBox.Show(_isPersian ? "فایل ماژول ظاهر Explorer پیدا نشد." : "The Explorer appearance module was not found.",
                "Win11 Darkify", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        try
        {
            var start = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"{scriptPath}\" -Mode {mode}",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using Process process = Process.Start(start) ?? throw new InvalidOperationException("PowerShell could not be started.");
            string output = process.StandardOutput.ReadToEnd();
            string error = process.StandardError.ReadToEnd();
            process.WaitForExit();

            if (process.ExitCode == 0)
            {
                SystemStatus.Text = _isPersian
                    ? (mode == "Apply" ? "حالت تاریک برنامه‌های ویندوز فعال شد؛ مقدار قبلی پشتیبان‌گیری شد." : "تنظیم تم قبلی ویندوز بازگردانی شد.")
                    : (mode == "Apply" ? "Windows app dark mode enabled; previous value backed up." : "Previous Windows app theme setting restored.");
                string note = _isPersian
                    ? "برای تازه‌شدن کامل File Explorer ممکن است لازم باشد پنجره‌های آن را ببندی و دوباره باز کنی یا از حساب خارج و دوباره وارد شوی."
                    : "To fully refresh File Explorer, close and reopen its windows; signing out and back in may be required.";
                MessageBox.Show((string.IsNullOrWhiteSpace(output) ? string.Empty : output.Trim() + Environment.NewLine + Environment.NewLine) + note,
                    "Win11 Darkify", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                string detail = string.IsNullOrWhiteSpace(error) ? output : error;
                MessageBox.Show(_isPersian ? $"تغییر ظاهر Explorer ناموفق بود:\n{detail}" : $"Explorer appearance change failed:\n{detail}",
                    "Win11 Darkify", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(_isPersian ? $"اجرای ماژول ناموفق بود:\n{ex.Message}" : $"Could not run the Explorer appearance module:\n{ex.Message}",
                "Win11 Darkify", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ShowExtensionsButton_Click(object sender, RoutedEventArgs e)
    {
        string warning = _isPersian
            ? "این گزینه پسوند فایل‌ها را در File Explorer برای حساب فعلی نمایش می‌دهد؛ مثلاً .exe و .pdf. تنظیم قبلی پشتیبان‌گیری می‌شود و قابل بازگردانی است. ادامه می‌دهی؟"
            : "This makes file extensions visible in File Explorer for the current user (for example, .exe and .pdf). The previous setting is backed up and can be restored. Continue?";
        if (MessageBox.Show(warning, "Win11 Darkify", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        RunExplorerExtensionsScript("Apply");
    }

    private void RestoreExtensionsButton_Click(object sender, RoutedEventArgs e)
    {
        string warning = _isPersian
            ? "نمایش پسوند فایل‌ها به تنظیم قبلی ذخیره‌شده برمی‌گردد. ادامه می‌دهی؟"
            : "This restores the file-extension visibility setting saved before Win11 Darkify changed it. Continue?";
        if (MessageBox.Show(warning, "Win11 Darkify", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        RunExplorerExtensionsScript("Restore");
    }

    private void RunExplorerExtensionsScript(string mode)
    {
        string scriptPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "Set-ExplorerFileExtensions.ps1");
        if (!System.IO.File.Exists(scriptPath))
        {
            MessageBox.Show(_isPersian ? "فایل تنظیمات پسوند Explorer پیدا نشد." : "The Explorer file-extension module was not found.",
                "Win11 Darkify", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        try
        {
            var start = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"{scriptPath}\" -Mode {mode}",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using Process process = Process.Start(start) ?? throw new InvalidOperationException("PowerShell could not be started.");
            string output = process.StandardOutput.ReadToEnd();
            string error = process.StandardError.ReadToEnd();
            process.WaitForExit();

            if (process.ExitCode == 0)
            {
                SystemStatus.Text = _isPersian
                    ? (mode == "Apply" ? "نمایش پسوند فایل‌ها فعال شد؛ تنظیم قبلی ذخیره شده است." : "تنظیم قبلی نمایش پسوند فایل‌ها بازگردانی شد.")
                    : (mode == "Apply" ? "File extensions are visible; the previous setting was backed up." : "Previous file-extension visibility setting restored.");
                if (!string.IsNullOrWhiteSpace(output))
                    MessageBox.Show(output.Trim(), "Win11 Darkify", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                string detail = string.IsNullOrWhiteSpace(error) ? output : error;
                MessageBox.Show(_isPersian ? $"تغییر تنظیم پسوندها ناموفق بود:\n{detail}" : $"Could not change the file-extension setting:\n{detail}",
                    "Win11 Darkify", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(_isPersian ? $"اجرای ماژول ناموفق بود:\n{ex.Message}" : $"Could not run the file-extension module:\n{ex.Message}",
                "Win11 Darkify", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ShowHiddenFilesButton_Click(object sender, RoutedEventArgs e)
    {
        string warning = _isPersian
            ? "این گزینه فایل‌ها و پوشه‌های مخفی معمولی را در File Explorer نمایش می‌دهد؛ فایل‌های محافظت‌شده سیستم‌عامل همچنان مخفی می‌مانند. تنظیم قبلی پشتیبان‌گیری می‌شود. ادامه می‌دهی؟"
            : "This shows normally hidden files and folders in File Explorer. Protected operating-system files remain hidden. The previous setting is backed up. Continue?";
        if (MessageBox.Show(warning, "Win11 Darkify", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        RunExplorerPreferenceScript("ShowHiddenFiles", "Apply");
    }

    private void RestoreHiddenFilesButton_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(_isPersian ? "تنظیم قبلی نمایش فایل‌های مخفی بازگردانی شود؟" : "Restore the previous hidden-files visibility setting?",
            "Win11 Darkify", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        RunExplorerPreferenceScript("ShowHiddenFiles", "Restore");
    }

    private void OpenToThisPCButton_Click(object sender, RoutedEventArgs e)
    {
        string warning = _isPersian
            ? "از این پس File Explorer به‌جای Home/Quick access با صفحه This PC باز می‌شود. تنظیم قبلی پشتیبان‌گیری می‌شود. ادامه می‌دهی؟"
            : "File Explorer will open to This PC instead of Home/Quick access. The previous setting is backed up. Continue?";
        if (MessageBox.Show(warning, "Win11 Darkify", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        RunExplorerPreferenceScript("OpenToThisPC", "Apply");
    }

    private void RestoreLaunchLocationButton_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(_isPersian ? "محل شروع قبلی File Explorer بازگردانی شود؟" : "Restore the previous File Explorer start location?",
            "Win11 Darkify", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        RunExplorerPreferenceScript("OpenToThisPC", "Restore");
    }

    private void RunExplorerPreferenceScript(string feature, string mode)
    {
        string scriptPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "Set-ExplorerPreferences.ps1");
        if (!System.IO.File.Exists(scriptPath))
        {
            MessageBox.Show(_isPersian ? "فایل تنظیمات Explorer پیدا نشد." : "The Explorer preferences module was not found.",
                "Win11 Darkify", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        try
        {
            var start = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"{scriptPath}\" -Feature {feature} -Mode {mode}",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using Process process = Process.Start(start) ?? throw new InvalidOperationException("PowerShell could not be started.");
            string output = process.StandardOutput.ReadToEnd();
            string error = process.StandardError.ReadToEnd();
            process.WaitForExit();

            if (process.ExitCode == 0)
            {
                string status = feature switch
                {
                    "ShowHiddenFiles" => mode == "Apply"
                        ? (_isPersian ? "نمایش فایل‌های مخفی فعال شد؛ فایل‌های محافظت‌شده سیستم همچنان مخفی‌اند." : "Hidden files are visible; protected system files remain hidden.")
                        : (_isPersian ? "تنظیم قبلی فایل‌های مخفی بازگردانی شد." : "Previous hidden-files setting restored."),
                    _ => mode == "Apply"
                        ? (_isPersian ? "File Explorer اکنون با This PC باز می‌شود." : "File Explorer will now open to This PC.")
                        : (_isPersian ? "محل شروع قبلی Explorer بازگردانی شد." : "Previous Explorer start location restored.")
                };
                SystemStatus.Text = status;
                if (!string.IsNullOrWhiteSpace(output))
                    MessageBox.Show(output.Trim(), "Win11 Darkify", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                string detail = string.IsNullOrWhiteSpace(error) ? output : error;
                MessageBox.Show(_isPersian ? $"تغییر تنظیم Explorer ناموفق بود:\n{detail}" : $"Could not change the Explorer preference:\n{detail}",
                    "Win11 Darkify", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(_isPersian ? $"اجرای ماژول ناموفق بود:\n{ex.Message}" : $"Could not run the Explorer preferences module:\n{ex.Message}",
                "Win11 Darkify", MessageBoxButton.OK, MessageBoxImage.Error);
        }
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
            ? "مشخصات رایانه را بررسی و ظاهر Dark Glass را پیش‌نمایش کن. تغییرات ویندوز فقط با تأیید تو و همراه با امکان بازگردانی انجام می‌شوند."
            : "Inspect your PC and preview Dark Glass. Windows changes are opt-in, confirmed, and include a restore path.";
        ScanButton.Content = _isPersian ? "بررسی این رایانه" : "Scan this PC";
        ThemeButton.Content = _isPersian ? "پیش‌نمایش Dark Glass" : "Preview Dark Glass";
        DockButton.Content = _isPersian ? "اجرای داک شناور" : "Launch floating dock";
        TaskbarGlassButton.Content = _isPersian ? "اعمال افکت شیشه‌ای تسک‌بار" : "Apply taskbar glass";
        FolderIconsButton.Content = _isPersian ? "اعمال آیکون پوشه‌های ویندوز ۱۱" : "Apply Windows 11 folder icons";
        RestoreIconsButton.Content = _isPersian ? "بازگردانی آیکون پوشه‌ها" : "Restore folder icons";
        ExplorerDarkModeButton.Content = _isPersian ? "فعال‌سازی حالت تاریک Explorer" : "Enable Explorer dark mode";
        RestoreExplorerThemeButton.Content = _isPersian ? "بازگردانی تم Explorer" : "Restore Explorer theme";
        ShowExtensionsButton.Content = _isPersian ? "نمایش پسوند فایل‌ها" : "Show file extensions";
        RestoreExtensionsButton.Content = _isPersian ? "بازگردانی تنظیم پسوندها" : "Restore extension setting";
        ShowHiddenFilesButton.Content = _isPersian ? "نمایش فایل‌های مخفی" : "Show hidden files";
        RestoreHiddenFilesButton.Content = _isPersian ? "بازگردانی تنظیم فایل‌های مخفی" : "Restore hidden files setting";
        OpenToThisPCButton.Content = _isPersian ? "بازشدن Explorer روی This PC" : "Open Explorer to This PC";
        RestoreLaunchLocationButton.Content = _isPersian ? "بازگردانی محل شروع Explorer" : "Restore Explorer start location";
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
            ? "تغییرات ویندوز فقط با تأیید تو و در محدوده حساب کاربری انجام می‌شوند؛ فایل‌های سیستمی جایگزین نمی‌شوند."
            : "Windows changes are opt-in and per-user; protected system files are never replaced.";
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
