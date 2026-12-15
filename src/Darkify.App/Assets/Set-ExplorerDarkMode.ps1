param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('Apply', 'Restore')]
    [string]$Mode
)

$ErrorActionPreference = 'Stop'
$relativeKey = 'Software\Microsoft\Windows\CurrentVersion\Themes\Personalize'
$valueName = 'AppsUseLightTheme'
$backupRoot = Join-Path $env:LOCALAPPDATA 'Win11Darkify'
$backupPath = Join-Path $backupRoot 'explorer-theme-backup.json'

function Send-ThemeChanged {
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class DarkifyExplorerNative {
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern IntPtr SendMessageTimeout(
        IntPtr hWnd, uint Msg, UIntPtr wParam, string lParam,
        uint fuFlags, uint uTimeout, out UIntPtr lpdwResult);
}
'@ -ErrorAction SilentlyContinue

    $result = [UIntPtr]::Zero
    [void][DarkifyExplorerNative]::SendMessageTimeout(
        [IntPtr]0xffff, 0x001A, [UIntPtr]::Zero,
        'ImmersiveColorSet', 2, 5000, [ref]$result)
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
                    $oldValue = $existingKey.GetValue($valueName, $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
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
        $key.SetValue($valueName, 0, [Microsoft.Win32.RegistryValueKind]::DWord)
    }
    finally {
        $key.Dispose()
    }

    Send-ThemeChanged
    Write-Output 'Windows app dark mode is enabled for the current user. Existing settings are backed up.'
    exit 0
}

if (-not (Test-Path -LiteralPath $backupPath)) {
    throw 'No Explorer theme backup was found. Nothing was changed.'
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
    throw 'The original theme key is missing and could not be restored.'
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
Send-ThemeChanged
Write-Output 'The previous Windows app theme setting has been restored.'
exit 0
