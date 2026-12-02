param([Parameter(Mandatory)][string]$OutputRoot)
$ErrorActionPreference = 'Stop'
$repository = Split-Path -Parent $PSScriptRoot
& (Join-Path $PSScriptRoot 'verify-dependency-licenses.ps1') -OutputRoot $OutputRoot
foreach ($mod in @('launchergoauth', 'launchergoserverbridge')) {
    $directory = Join-Path $OutputRoot "EmbeddedMods/$mod"
    if (!(Test-Path -LiteralPath $directory)) { continue }
    foreach ($name in @('LICENSE.txt', 'modinfo.json')) {
        $source = if ($name -eq 'LICENSE.txt') { Join-Path $repository 'LICENSE' }
            else { Join-Path $repository "LauncherGo.Services/EmbeddedMods/$mod/$name" }
        $file = Join-Path $directory $name
        if ([IO.File]::ReadAllText($file).Replace("`r`n", "`n").TrimEnd() -cne [IO.File]::ReadAllText($source).Replace("`r`n", "`n").TrimEnd()) {
            throw "Stale embedded mod notice or metadata: $file"
        }
    }
}
