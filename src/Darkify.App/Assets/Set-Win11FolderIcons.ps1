param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('Apply', 'Restore')]
    [string]$Mode
)

$ErrorActionPreference = 'Stop'
$root = Join-Path $env:LOCALAPPDATA 'Win11Darkify'
$assetDir = Join-Path $root 'Icons'
$backupFile = Join-Path $root 'folder-icon-backup.json'
$iconPath = Join-Path $assetDir 'Windows11-Folder.ico'
$targets = @(
    'Software\Classes\Directory\DefaultIcon',
    'Software\Classes\Folder\DefaultIcon'
)

function Notify-Shell {
    if (-not ('DarkifyShellNotify' -as [type])) {
        Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class DarkifyShellNotify {
    [DllImport("shell32.dll")]
    public static extern void SHChangeNotify(uint eventId, uint flags, IntPtr item1, IntPtr item2);
}
'@
    }
    # SHCNE_ASSOCCHANGED, SHCNF_IDLIST
    [DarkifyShellNotify]::SHChangeNotify(0x08000000, 0, [IntPtr]::Zero, [IntPtr]::Zero)
}

if ($Mode -eq 'Apply') {
    New-Item -ItemType Directory -Force -Path $assetDir | Out-Null

    if (-not (Test-Path $backupFile)) {
        $snapshot = foreach ($subKey in $targets) {
            $key = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($subKey, $false)
            $keyExisted = $null -ne $key
            $valueExisted = $false
            $value = $null
            $kind = 'String'
            if ($keyExisted) {
                $valueExisted = $key.GetValueNames() -contains ''
                if ($valueExisted) {
                    $value = $key.GetValue('', $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
                    $kind = [string]$key.GetValueKind('').ToString()
                }
                $key.Dispose()
            }
            [pscustomobject]@{
                Path = $subKey
                KeyExisted = $keyExisted
                ValueExisted = $valueExisted
                Value = $value
                Kind = $kind
            }
        }
        $snapshot | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $backupFile -Encoding UTF8
    }

    Add-Type -AssemblyName System.Drawing
    $bitmap = [System.Drawing.Bitmap]::new(256, 256)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.Clear([System.Drawing.Color]::Transparent)

    $folderPath = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $folderPath.AddPolygon([System.Drawing.Point[]]@(
        [System.Drawing.Point]::new(25, 68),
        [System.Drawing.Point]::new(25, 48),
        [System.Drawing.Point]::new(105, 48),
        [System.Drawing.Point]::new(128, 70),
        [System.Drawing.Point]::new(224, 70),
        [System.Drawing.Point]::new(224, 198),
        [System.Drawing.Point]::new(25, 198)
    ))
    $folderBrush = [System.Drawing.Drawing2D.LinearGradientBrush]::new(
        [System.Drawing.Point]::new(30, 55),
        [System.Drawing.Point]::new(220, 205),
        [System.Drawing.Color]::FromArgb(255, 91, 157, 255),
        [System.Drawing.Color]::FromArgb(255, 43, 91, 190)
    )
    $graphics.FillPath($folderBrush, $folderPath)
    $shine = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(65, 255, 255, 255))
    $graphics.FillRectangle($shine, 38, 84, 172, 12)

    $pngStream = New-Object System.IO.MemoryStream
    $bitmap.Save($pngStream, [System.Drawing.Imaging.ImageFormat]::Png)
    $png = $pngStream.ToArray()
    $icoStream = [System.IO.File]::Open($iconPath, [System.IO.FileMode]::Create)
    $writer = New-Object System.IO.BinaryWriter($icoStream)
    $writer.Write([UInt16]0)
    $writer.Write([UInt16]1)
    $writer.Write([UInt16]1)
    $writer.Write([Byte]0)
    $writer.Write([Byte]0)
    $writer.Write([Byte]0)
    $writer.Write([Byte]0)
    $writer.Write([UInt16]1)
    $writer.Write([UInt16]32)
    $writer.Write([UInt32]$png.Length)
    $writer.Write([UInt32]22)
    $writer.Write($png)
    $writer.Dispose()
    $icoStream.Dispose()
    $pngStream.Dispose()
    $shine.Dispose()
    $folderBrush.Dispose()
    $folderPath.Dispose()
    $graphics.Dispose()
    $bitmap.Dispose()

    foreach ($subKey in $targets) {
        $key = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($subKey)
        try { $key.SetValue('', "$iconPath,0", [Microsoft.Win32.RegistryValueKind]::String) }
        finally { $key.Dispose() }
    }

    Notify-Shell
    Write-Output 'Windows 11-inspired folder icons applied. Original per-user icon values were backed up.'
    exit 0
}

if (-not (Test-Path $backupFile)) {
    throw 'No Win11 Darkify folder-icon backup was found. Nothing was changed.'
}

$snapshot = Get-Content -LiteralPath $backupFile -Raw | ConvertFrom-Json
foreach ($entry in $snapshot) {
    if ($entry.KeyExisted) {
        $key = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey([string]$entry.Path)
        try {
            if ($entry.ValueExisted) {
                $originalKind = [System.Enum]::Parse([Microsoft.Win32.RegistryValueKind], [string]$entry.Kind)
                $key.SetValue('', [string]$entry.Value, $originalKind)
            } else {
                $key.DeleteValue('', $false)
            }
        } finally { $key.Dispose() }
    } else {
        [Microsoft.Win32.Registry]::CurrentUser.DeleteSubKeyTree([string]$entry.Path, $false)
    }
}
Notify-Shell
Remove-Item -LiteralPath $backupFile -Force
Write-Output 'Original per-user folder icon settings restored.'
exit 0
