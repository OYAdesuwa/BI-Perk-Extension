param(
    [string]$EngineRoot = 'D:\Epic Games\UE_4.27\UE_4.27'
)
$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent $PSScriptRoot
$Project = Join-Path $Root 'FSD\FSD.uproject'
$Script = Join-Path $PSScriptRoot 'inspect_assets.py'
$ScriptArg = $Script.Replace('\', '/')
$PythonCommand = "exec(compile(open(r'$ScriptArg', encoding='utf-8').read(), r'$ScriptArg', 'exec'))"
$EditorCmd = Join-Path $EngineRoot 'Engine\Binaries\Win64\UE4Editor-Cmd.exe'
foreach ($path in @($Project, $Script, $EditorCmd)) {
    if (-not (Test-Path -LiteralPath $path)) { throw "Missing: $path" }
}
& $EditorCmd $Project '-run=pythonscript' "-script=`"$PythonCommand`"" '-unattended' '-nullrhi' '-log'
if ($LASTEXITCODE -ne 0) { throw "Editor inspection failed: $LASTEXITCODE" }
$Output = Join-Path $Root 'build\editor-inspection.json'
if (-not (Test-Path -LiteralPath $Output)) { throw "Inspection output missing: $Output" }
Get-Item -LiteralPath $Output | Select-Object FullName, Length, LastWriteTime
