param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('ShowHiddenFiles', 'OpenToThisPC')]
    [string]$Feature,

    [Parameter(Mandatory = $true)]
    [ValidateSet('Apply', 'Restore')]
    [string]$Mode
)

$ErrorActionPreference = 'Stop'
$relativeKey = 'Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced'
$backupRoot = Join-Path $env:LOCALAPPDATA 'Win11Darkify'
New-Item -ItemType Directory -Path $backupRoot -Force | Out-Null

switch ($Feature) {
    'ShowHiddenFiles' {
        $valueName = 'Hidden'
        $targetValue = 1
        $backupPath = Join-Path $backupRoot 'explorer-hidden-files-backup.json'
    }
    'OpenToThisPC' {
        $valueName = 'LaunchTo'
        $targetValue = 1
        $backupPath = Join-Path $backupRoot 'explorer-launch-location-backup.json'
    }
}

function Refresh-Explorer {
    if (-not ('DarkifyExplorerPreferenceRefresh' -as [type])) {
        Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class DarkifyExplorerPreferenceRefresh {
    [DllImport("shell32.dll")]
    public static extern void SHChangeNotify(int eventId, uint flags, IntPtr item1, IntPtr item2);
}
'@
    }
    [DarkifyExplorerPreferenceRefresh]::SHChangeNotify(0x08000000, 0x0000, [IntPtr]::Zero, [IntPtr]::Zero)
}

if ($Mode -eq 'Apply') {
    if (-not (Test-Path -LiteralPath $backupPath)) {
        $existingKey = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($relativeKey, $false)
        $keyExisted = $null -ne $existingKey
        $valueExists = $false
        $oldValue = $null
        $oldKind = 'DWord'

        if ($existingKey) {
            try {
                $valueExists = $existingKey.GetValueNames() -contains $valueName
                if ($valueExists) {
                    $oldValue = $existingKey.GetValue($valueName, $null)
                    $oldKind = $existingKey.GetValueKind($valueName).ToString()
                }
            }
            finally {
                $existingKey.Dispose()
            }
        }

        [pscustomobject]@{
            Feature = $Feature
            KeyExisted = $keyExisted
            ValueExists = $valueExists
            Value = $oldValue
            Kind = $oldKind
        } | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $backupPath -Encoding UTF8
    }

    $key = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($relativeKey)
    try {
        $key.SetValue($valueName, $targetValue, [Microsoft.Win32.RegistryValueKind]::DWord)
    }
    finally {
        $key.Dispose()
    }

    Refresh-Explorer

    if ($Feature -eq 'ShowHiddenFiles') {
        Write-Output 'Hidden files are now visible in File Explorer. Protected operating-system files remain hidden.'
    }
    else {
        Write-Output 'File Explorer is now configured to open to This PC.'
    }
    exit 0
}

if (-not (Test-Path -LiteralPath $backupPath)) {
    throw "No backup exists for $Feature. Nothing was changed."
}

$backup = Get-Content -LiteralPath $backupPath -Raw | ConvertFrom-Json
if ($backup.Feature -ne $Feature) {
    throw 'The backup does not match the requested Explorer preference.'
}

$key = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($relativeKey, $true)
if ($null -eq $key -and $backup.KeyExisted) {
    $key = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($relativeKey)
}

if ($key) {
    try {
        if ($backup.ValueExists) {
            $kind = [System.Enum]::Parse([Microsoft.Win32.RegistryValueKind], [string]$backup.Kind)
            $key.SetValue($valueName, $backup.Value, $kind)
        }
        else {
            $key.DeleteValue($valueName, $false)
        }
    }
    finally {
        $key.Dispose()
    }
}
elseif ($backup.ValueExists) {
    throw 'The original Explorer settings key is missing and could not be restored.'
}

if (-not $backup.KeyExisted) {
    $checkKey = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($relativeKey, $false)
    if ($checkKey) {
        try {
            if ($checkKey.GetValueNames().Count -eq 0 -and $checkKey.GetSubKeyNames().Count -eq 0) {
                $checkKey.Dispose()
                $checkKey = $null
                [Microsoft.Win32.Registry]::CurrentUser.DeleteSubKey($relativeKey, $false)
            }
        }
        finally {
            if ($checkKey) { $checkKey.Dispose() }
        }
    }
}

Remove-Item -LiteralPath $backupPath -Force
Refresh-Explorer

if ($Feature -eq 'ShowHiddenFiles') {
    Write-Output 'The previous hidden-files visibility setting has been restored.'
}
else {
    Write-Output 'The previous File Explorer start location has been restored.'
}
exit 0
