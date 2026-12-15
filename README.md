# Win11 Darkify

**A bilingual Windows appearance customization suite inspired by Windows 11.**

Win11 Darkify is an independent customization project for Windows 10. Its first design target is a Dark Glass desktop with a floating-taskbar workflow, modern desktop styling, and a guided restore experience.

> This project customizes appearance. It does not convert Windows 10 into Windows 11 or install a different operating system.

## Current status — Preview foundation and packaging

The Windows CI workflow now builds a self-contained `win-x64` publish and packages two downloadable outputs as a GitHub Actions artifact:

- `Win11-Darkify-Setup-1.0.0.exe` — per-user installer (no administrator rights required)
- `Win11-Darkify-Portable-win-x64.zip` — portable application package

These packages contain the current preview app. The installer does not apply any system changes automatically. Taskbar glass, folder icons, the Windows app dark-mode setting, Explorer file-extension visibility, hidden-file visibility, and the Explorer start location are opt-in and must be enabled manually from the app.

To download them, open the repository's **Actions** tab, select the latest successful **Build and Package** run, and download the `Win11-Darkify-Windows-x64` artifact.

The repository currently contains an early WPF application with:

- Persian / English interface toggle
- Basic Windows edition, display-version, and architecture scan
- Initial memory-availability estimate
- Safety-first restore placeholder
- A separate, always-on-top floating launcher with Fluent-style glyph icons, rounded hover-responsive controls, a soft entrance animation, and shortcuts to installed apps, This PC, Settings, and Darkify
- An opt-in Windows taskbar blur/glass effect using the Windows composition API, with an explicit confirmation and in-app reset
- An opt-in Windows 11-inspired folder icon pack for the current user; it generates its own ICO asset, backs up existing per-user `Directory` and `Folder` icon values, and provides a restore action
- Explorer icon refresh notification after applying or restoring the folder icon pack; some cached icons may require restarting Explorer or signing out
- An opt-in per-user Windows app dark-mode toggle that can enable dark appearance in File Explorer and other compatible apps; the previous `AppsUseLightTheme` value is backed up and can be restored
- An opt-in File Explorer option to show known file-name extensions; the previous per-user `HideFileExt` value and registry value type are backed up and restored exactly
- Explorer receives a shell association refresh notification after changing extension visibility or the additional per-user preferences; existing windows may need to be refreshed
- Optional per-user Explorer preferences to show normally hidden files (without exposing protected operating-system files) and open Explorer to This PC instead of Home/Quick access; each setting has an independent backup and restore action
- The taskbar effect is a visual overlay only; it does not replace Explorer or alter taskbar layout. Folder icon and app-theme modules use reversible per-user registry settings; no protected system files are replaced

The application is an early scaffold, not yet a complete customizer or installer.

## Target environment

- Windows 10 22H2, x64 (primary compatibility target)
- .NET 8 SDK / Windows Desktop Runtime
- C# and WPF
- PowerShell for future setup and diagnostics scripts

## Build and run

Install the .NET 8 SDK on Windows, then run:

```powershell
dotnet build .\src\Darkify.App\Darkify.App.csproj -c Release
dotnet run --project .\src\Darkify.App\Darkify.App.csproj
```

## Roadmap

- [x] Initial bilingual WPF dashboard
- [x] Basic system information scan
- [ ] Accurate hardware inventory (including GPU and installed RAM)
- [ ] Dark Glass theme preview and reversible application
- [x] Independent floating launcher (non-replacement overlay; Windows taskbar remains intact)
- [ ] True shell-integrated floating taskbar configuration with compatibility checks
- [ ] Broader system-wide Windows 11-inspired icon and wallpaper packs
- [x] Reversible per-user Windows 11-inspired folder icon pack
- [x] First Fluent-style icon and entrance-animation pass for the floating launcher
- [x] Reversible per-user Windows app dark-mode setting for File Explorer and compatible apps
- [x] Reversible File Explorer file-extension visibility setting
- [x] Reversible hidden-files visibility and Explorer start-location preferences
- [ ] Explorer appearance options beyond folder icons
- [ ] Backup and restore workflow
- [ ] Automatic mode and advanced manual controls
- [ ] Reproducible GitHub Actions build and release artifacts

## Safety principles

- Explain each system-level change before applying it.
- Ask for explicit confirmation before modifying Windows settings.
- Prefer documented Windows APIs and reversible settings.
- Never silently replace protected system files.
- Keep a clear restore path and log every applied change.
- Treat third-party customization tools as optional dependencies and verify their source and compatibility.

## License

MIT. See [LICENSE](LICENSE).
