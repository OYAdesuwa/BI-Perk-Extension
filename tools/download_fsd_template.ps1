$ErrorActionPreference = 'Continue'
$dest = 'D:\demo\deep rock mod\modkit'
New-Item -ItemType Directory -Force -Path $dest | Out-Null
$zip = Join-Path $dest 'FSD-Template.zip'
$urls = @(
    'https://codeload.github.com/DRG-Modding/FSD-Template/zip/refs/heads/main',
    'https://github.com/DRG-Modding/FSD-Template/archive/refs/heads/main.zip'
)
$ok = $false
foreach ($u in $urls) {
    for ($i = 1; $i -le 3; $i++) {
        try {
            Write-Output ('attempt ' + $i + ': ' + $u)
            $ProgressPreference = 'SilentlyContinue'
            Invoke-WebRequest -Uri $u -OutFile $zip -TimeoutSec 600 -UseBasicParsing
            if ((Get-Item -LiteralPath $zip).Length -gt 10MB) { $ok = $true; break }
        } catch {
            Write-Output ('failed: ' + $_.Exception.Message)
        }
    }
    if ($ok) { break }
}
if (-not $ok) { Write-Output 'DOWNLOAD_FAILED'; exit 1 }
$size = [math]::Round((Get-Item -LiteralPath $zip).Length / 1MB, 1)
Write-Output ('downloaded ' + $size + ' MB')
Expand-Archive -LiteralPath $zip -DestinationPath $dest -Force
$dir = Get-ChildItem -LiteralPath $dest -Directory | Where-Object { $_.Name -like 'FSD-Template*' } | Select-Object -First 1
if ($dir) {
    $target = Join-Path $dest 'FSD-Template'
    if (Test-Path -LiteralPath $target) { Remove-Item -LiteralPath $target -Recurse -Force }
    Rename-Item -LiteralPath $dir.FullName -NewName 'FSD-Template'
    $s = Get-ChildItem -LiteralPath $target -Recurse -File | Measure-Object -Property Length -Sum
    Write-Output ('extracted ' + $s.Count + ' files, ' + [math]::Round($s.Sum / 1MB, 1) + ' MB')
}
