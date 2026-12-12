param(
    [string]$EngineRoot = 'D:\Epic Games\UE_4.27\UE_4.27',
    [string]$ModName = 'BIPerkExtension',
    [string]$BaselineRoot = '',
    [string]$OverrideRoot = ''
)

$ErrorActionPreference = 'Stop'
$Root = $PSScriptRoot
$UnrealPak = Join-Path $EngineRoot 'Engine\Binaries\Win64\UnrealPak.exe'
$BuildRoot = Join-Path $Root 'build'
$Stage = Join-Path $BuildRoot 'PackageInput'

if (-not $BaselineRoot) {
    $BaselineRoot = Join-Path $Root 'baseline-cooked'
}
if (-not $OverrideRoot) {
    $OverrideRoot = Join-Path $BuildRoot 'generated'
}

if (-not (Test-Path -LiteralPath $UnrealPak)) {
    throw "UnrealPak.exe is missing: $UnrealPak"
}
if (-not (Test-Path -LiteralPath $BaselineRoot)) {
    throw "Baseline cooked directory is missing: $BaselineRoot"
}

$AllowedPrefixes = @(
    'FSD\Content\_AssemblyStorm\BuildInspector\',
    'FSD\Content\_Interop\StateManager\'
)

function Test-AllowedRelativePath([string]$RelPath) {
    $norm = $RelPath.Replace('/', '\').TrimStart('\')
    if ($norm -match '(?i)AssetRegistry\.bin$') { return $false }
    if ($norm -match '(?i)\\_ModHub\\') { return $false }
    foreach ($prefix in $AllowedPrefixes) {
        if ($norm.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
            return $true
        }
    }
    return $false
}

function Copy-WhitelistedTree([string]$SourceRoot, [string]$DestRoot) {
    if (-not (Test-Path -LiteralPath $SourceRoot)) { return 0 }
    $srcFull = [IO.Path]::GetFullPath($SourceRoot).TrimEnd('\') + '\'
    $count = 0
    Get-ChildItem -LiteralPath $SourceRoot -Recurse -File | ForEach-Object {
        $rel = $_.FullName.Substring($srcFull.Length)
        if ($_.Extension -ieq '.lnk') {
            Write-Host "Skipping shortcut file: $rel"
            return
        }
        if (-not (Test-AllowedRelativePath $rel)) {
            throw "Refusing to pack non-whitelisted file: $rel"
        }
        $dst = Join-Path $DestRoot $rel
        $dstDir = Split-Path -Parent $dst
        if (-not (Test-Path -LiteralPath $dstDir)) {
            New-Item -ItemType Directory -Force -Path $dstDir | Out-Null
        }
        Copy-Item -LiteralPath $_.FullName -Destination $dst -Force
        $count++
    }
    return $count
}

New-Item -ItemType Directory -Force -Path $BuildRoot | Out-Null
if (Test-Path -LiteralPath $Stage) {
    Get-ChildItem -LiteralPath $Stage -Force | Remove-Item -Recurse -Force
} else {
    New-Item -ItemType Directory -Force -Path $Stage | Out-Null
}

$baseCount = Copy-WhitelistedTree $BaselineRoot $Stage
$overrideCount = Copy-WhitelistedTree $OverrideRoot $Stage
Write-Output "Staged $baseCount baseline files, overlaid $overrideCount generated files."

$Pak = Join-Path $BuildRoot ($ModName + '.pak')
$InputFile = Join-Path $BuildRoot 'pak-input.txt'
$mapping = '"' + (Join-Path $Stage '*') + '" "../../../"'
[System.IO.File]::WriteAllText($InputFile, $mapping + "`r`n", (New-Object System.Text.UTF8Encoding($false)))

& $UnrealPak $Pak "-Create=$InputFile"
if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $Pak)) {
    throw "UnrealPak failed with exit code $LASTEXITCODE"
}

# Post-pack verification: mount point, zero AssetRegistry.bin, zero _ModHub, paired .uasset/.uexp
$listOutput = & $UnrealPak $Pak -List
$entries = @()
$mountPoint = ''
foreach ($line in $listOutput) {
    if ($line -match 'Mount point (.+)$') {
        $mountPoint = $Matches[1].Trim()
    } elseif ($line -match 'LogPakFile: Display: "([^"]+)" offset:') {
        $entries += $Matches[1]
    }
}

if ($mountPoint -ne '../../../' -and $mountPoint -ne '../../../FSD/Content/') {
    throw "Unexpected mount point: '$mountPoint'"
}
if ($entries.Count -eq 0) {
    throw "Packed .pak has 0 entries!"
}
foreach ($e in $entries) {
    $resolved = ($mountPoint + $e) -replace '^(\.\./)+', ''
    if (-not (Test-AllowedRelativePath $resolved)) {
        throw "Audit FAILED: forbidden entry in .pak: $mountPoint$e"
    }
}

$uassets = $entries | Where-Object { $_ -like '*.uasset' } | ForEach-Object { $_ -replace '\.uasset$', '' }
$uexps = $entries | Where-Object { $_ -like '*.uexp' } | ForEach-Object { $_ -replace '\.uexp$', '' }
$unpaired = Compare-Object $uassets $uexps
if ($unpaired) {
    throw "Audit FAILED: unpaired .uasset/.uexp entries detected!"
}

$Zip = Join-Path $BuildRoot ($ModName + '.zip')
if (Test-Path -LiteralPath $Zip) {
    Remove-Item -LiteralPath $Zip -Force
}
Compress-Archive -LiteralPath $Pak -DestinationPath $Zip
$hash = Get-FileHash -Algorithm SHA256 -LiteralPath $Pak

[PSCustomObject]@{
    Pak        = $Pak
    Zip        = $Zip
    MountPoint = $mountPoint
    Entries    = $entries.Count
    Pairs      = $uassets.Count
    Bytes      = (Get-Item -LiteralPath $Pak).Length
    SHA256     = $hash.Hash
} | Format-List
