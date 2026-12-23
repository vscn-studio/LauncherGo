param([string]$OutputDirectory = (Join-Path $PSScriptRoot '../artifacts/release-mods'))
$ErrorActionPreference = 'Stop'
$repository = Split-Path -Parent $PSScriptRoot
$output = [IO.Directory]::CreateDirectory($OutputDirectory).FullName

# These are the same payloads used by the launcher and the standalone extensions.
$mods = @(
    @{ Id = 'launchergoauth'; Source = 'LauncherGo.Services/EmbeddedMods/launchergoauth'; Files = @('serverauth.dll') }
    @{ Id = 'serverbridge'; Source = 'LauncherGo.Services/EmbeddedMods/serverbridge'
       Files = @('serverbridge.dll', 'modicon.png', 'LithosProbe-LICENSE.txt', 'Diagnostics-NOTICES.txt') }
    @{ Id = 'launchergoredirect'; Source = 'plugins/lanchergo-gataway/src/Resources/launchergoredirect'; Files = @('launchergoredirect.dll') }
    @{ Id = 'servermap'; Source = 'plugins/lanchergo-servermap/src/Resources/servermap.zip'
       Files = @('ServerMap.dll', 'THIRD_PARTY_NOTICES.txt', 'VS-LiveMap-Revival-LICENSE.txt', 'WebCartographer-LICENSE.txt') }
)

foreach ($mod in $mods) {
    $source = Join-Path $repository $mod.Source
    $staged = Join-Path $output ([guid]::NewGuid().ToString('N') + '.tmp')
    try {
        if ($source.EndsWith('.zip')) {
            # Keep Server Map's assets and notices intact, without nesting its ZIP.
            [IO.File]::Copy($source, $staged)
        } else {
            [IO.Compression.ZipFile]::CreateFromDirectory($source, $staged, [IO.Compression.CompressionLevel]::Optimal, $false)
        }
        $archive = [IO.Compression.ZipFile]::OpenRead($staged)
        try {
            foreach ($name in @('modinfo.json', 'LICENSE.txt', 'README.txt') + $mod.Files) {
                $entry = $archive.GetEntry($name)
                if (!$entry -or !$entry.Length) { throw "Missing or empty $name in $source" }
            }
            $reader = [IO.StreamReader]::new($archive.GetEntry('modinfo.json').Open())
            try { $info = $reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() }
            if ($info.modid -cne $mod.Id -or $info.version -cnotmatch '^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$') {
                throw "Invalid mod ID or version in $source"
            }
        } finally { $archive.Dispose() }

        $name = "$($mod.Id)-$($info.version).zip"
        [IO.File]::Move($staged, (Join-Path $output $name), $true)
        Write-Output "Packaged $name"
    } finally { [IO.File]::Delete($staged) }
}
