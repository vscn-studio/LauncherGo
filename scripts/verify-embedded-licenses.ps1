param([Parameter(Mandatory)][string]$OutputRoot)
$ErrorActionPreference = 'Stop'
$repository = Split-Path -Parent $PSScriptRoot
& (Join-Path $PSScriptRoot 'verify-dependency-licenses.ps1') -OutputRoot $OutputRoot
foreach ($mod in @('launchergoauth', 'serverbridge')) {
    $directory = Join-Path $OutputRoot "EmbeddedMods/$mod"
    if (!(Test-Path -LiteralPath $directory)) { throw "Missing embedded mod: $directory" }
    $files = @('LICENSE.txt', 'modinfo.json')
    if ($mod -eq 'serverbridge') { $files += @('modicon.png', 'serverbridge.dll', 'LithosProbe-LICENSE.txt', 'Diagnostics-NOTICES.txt') }
    foreach ($name in $files) {
        $source = if ($name -eq 'LICENSE.txt') { Join-Path $repository 'LICENSE' }
            else { Join-Path $repository "LauncherGo.Services/EmbeddedMods/$mod/$name" }
        $file = Join-Path $directory $name
        $same = if ($name.EndsWith('.txt') -or $name.EndsWith('.json')) {
            [IO.File]::ReadAllText($file).Replace("`r`n", "`n").TrimEnd() -ceq [IO.File]::ReadAllText($source).Replace("`r`n", "`n").TrimEnd()
        } else {
            (Get-FileHash -LiteralPath $source).Hash -eq (Get-FileHash -LiteralPath $file).Hash
        }
        if (!$same) {
            throw "Stale embedded mod notice or metadata: $file"
        }
    }
}
