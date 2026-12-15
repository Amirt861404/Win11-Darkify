param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('Apply', 'Restore')]
    [string]$Mode
)

$ErrorActionPreference = 'Stop'
$relativeKey = 'Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced'
$valueName = 'HideFileExt'
$backupRoot = Join-Path $env:LOCALAPPDATA 'Win11Darkify'
$backupPath = Join-Path $backupRoot 'explorer-file-extensions-backup.json'

function Refresh-Explorer {
    if (-not ('DarkifyExplorerRefresh' -as [type])) {
        Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class DarkifyExplorerRefresh {
    [DllImport("shell32.dll")]
    public static extern void SHChangeNotify(int eventId, uint flags, IntPtr item1, IntPtr item2);
}
'@
    }
    [DarkifyExplorerRefresh]::SHChangeNotify(0x08000000, 0x0000, [IntPtr]::Zero, [IntPtr]::Zero)
}

if ($Mode -eq 'Apply') {
    New-Item -ItemType Directory -Path $backupRoot -Force | Out-Null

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
            KeyExisted = $keyExisted
            ValueExists = $valueExists
            Value = $oldValue
            Kind = $oldKind
        } | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $backupPath -Encoding UTF8
    }

    $key = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($relativeKey)
    try {
        # HideFileExt=0 makes known file extensions visible in Explorer.
        $key.SetValue($valueName, 0, [Microsoft.Win32.RegistryValueKind]::DWord)
    }
    finally {
        $key.Dispose()
    }

    Refresh-Explorer
    Write-Output 'File name extensions are now visible for the current user. The previous setting is backed up.'
    exit 0
}

if (-not (Test-Path -LiteralPath $backupPath)) {
    throw 'No File Explorer extension-setting backup was found. Nothing was changed.'
}

$backup = Get-Content -LiteralPath $backupPath -Raw | ConvertFrom-Json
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
Write-Output 'The previous File Explorer file-extension visibility setting has been restored.'
exit 0
