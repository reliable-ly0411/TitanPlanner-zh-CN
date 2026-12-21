# Read-only Windows PowerShell 5.1 check for the historical MSI upgrade fixtures.
# Usage: powershell.exe -NoProfile -NonInteractive -File check_msi_baseline.ps1 -Path C:\QA\TitanPlanner-zh-CN.msi
[CmdletBinding()]
param([Parameter(Mandatory)][string] $Path)

$ErrorActionPreference = 'Stop'
$file = Get-Item -LiteralPath $Path
if ($file -isnot [IO.FileInfo] -or $file.Extension -ine '.msi') { throw 'Expected an MSI file' }
$fixture = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'tests\fixtures\msi_upgrade.json') | ConvertFrom-Json
$hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $file.FullName).Hash
$matchesByHash = @($fixture.releases.PSObject.Properties | Where-Object { $_.Value.sha256 -eq $hash })
if ($matchesByHash.Count -ne 1) { throw 'Not a known historical MSI. Database not opened.' }
$expected = $matchesByHash[0].Value

function Read-InstallerRows([string]$Query, [scriptblock]$ProcessRow) {
    $view = $database.OpenView($Query)
    try {
        # Windows PowerShell 5.1 can emit a null for each COM lifecycle call.
        # Keep only callback output without filtering any fetched record.
        [void]$view.Execute()
        while ($record = $view.Fetch()) {
            try { & $ProcessRow $record }
            finally { [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($record) }
        }
    } finally {
        [void]$view.Close()
        [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($view)
    }
}

$installer = New-Object -ComObject WindowsInstaller.Installer
$database = $null
try {
    $database = $installer.OpenDatabase($file.FullName, 0) # MSIDBOPEN_READONLY
    $properties = @{}
    Read-InstallerRows 'SELECT `Property`, `Value` FROM `Property`' {
        param($r)
        $properties[$r.StringData(1)] = $r.StringData(2)
    }
    if ($properties.ProductName -ne 'TitanPlanner-zh-CN' -or $properties.ProductLanguage -ne '2052' -or
        $properties.ProductVersion -ne $expected.version -or $properties.ProductCode -ne $expected.product -or
        $properties.UpgradeCode -ne $fixture.upgrade) { throw 'Unexpected Product or Upgrade identity' }

    $rules = @(Read-InstallerRows 'SELECT `UpgradeCode`, `VersionMin`, `VersionMax`, `Attributes`, `ActionProperty` FROM `Upgrade`' {
        param($r)
        if ($r.StringData(1) -ne $fixture.upgrade) { throw 'Unexpected upgrade family' }
        ($r.StringData(2), $r.StringData(3), $r.IntegerData(4), $r.StringData(5)) -join '|'
    })
    if ($rules.Count -ne 2 -or $rules -notcontains "|$($expected.version)|1|WIX_UPGRADE_DETECTED" -or
        $rules -notcontains "$($expected.version)||2|WIX_DOWNGRADE_DETECTED") { throw 'Unexpected Upgrade rows' }

    $conditions = @(Read-InstallerRows 'SELECT `Condition` FROM `LaunchCondition`' {
        param($r)
        $r.StringData(1)
    })
    if ($conditions -notcontains 'NOT WIX_DOWNGRADE_DETECTED') { throw 'Missing downgrade block' }

    $sequence = @{}
    Read-InstallerRows 'SELECT `Action`, `Sequence` FROM `InstallExecuteSequence`' {
        param($r)
        $sequence[$r.StringData(1)] = $r.IntegerData(2)
    }
    if ($sequence.InstallInitialize -ne 1500 -or $sequence.RemoveExistingProducts -ne 1501) {
        throw 'Unexpected RemoveExistingProducts schedule'
    }

    # Canonical Component rows in ordinal ID order, UTF-8 with LF separators only.
    [string[]]$components = Read-InstallerRows 'SELECT `Component`, `ComponentId`, `Directory_`, `Attributes`, `Condition`, `KeyPath` FROM `Component`' {
        param($r)
        ($r.StringData(1), $r.StringData(2), $r.StringData(3), $r.IntegerData(4), $r.StringData(5), $r.StringData(6)) -join '|'
    }
    [array]::Sort($components, [StringComparer]::Ordinal)
    $sha256 = [Security.Cryptography.SHA256]::Create()
    try {
        $bytes = [Text.Encoding]::UTF8.GetBytes(($components -join "`n"))
        $digest = [BitConverter]::ToString($sha256.ComputeHash($bytes)).Replace('-', '')
    } finally { $sha256.Dispose() }
    if ($components.Count -ne $expected.components -or $digest -ne $expected.componentDigest) {
        throw 'Historical component identities or key paths differ'
    }
    [pscustomobject]@{
        ReadOnly = $true
        Source = $matchesByHash[0].Name
        SHA256 = $hash
        ProductVersion = $properties.ProductVersion
        ProductCode = $properties.ProductCode
        UpgradeCode = $properties.UpgradeCode
        UpgradeRows = $rules.Count
        RemoveExistingProducts = $sequence.RemoveExistingProducts
        Components = $components.Count
        ComponentDigest = $digest
    } | ConvertTo-Json -Compress
} finally {
    if ($null -ne $database) { [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($database) }
    [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($installer)
}
