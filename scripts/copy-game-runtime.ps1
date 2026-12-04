param([Parameter(Mandatory)][string]$PublishDirectory)
$ErrorActionPreference = 'Stop'
$dotnet = (Get-Command dotnet -CommandType Application | Select-Object -First 1).Source
$root = Split-Path -Parent $dotnet
$framework = Get-ChildItem -LiteralPath (Join-Path $root 'shared/Microsoft.NETCore.App') -Directory |
    Where-Object Name -Match '^11\.0\.\d+$' | Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1
if (!$framework) { throw 'The portable package needs the x64 .NET 11 runtime.' }
$target = Join-Path (Resolve-Path -LiteralPath $PublishDirectory) 'game-runtime'
foreach ($folder in @("host/fxr/$($framework.Name)", "shared/Microsoft.NETCore.App/$($framework.Name)")) {
    $destination = New-Item -ItemType Directory -Path (Join-Path $target $folder) -Force
    Get-ChildItem -LiteralPath (Join-Path $root $folder) -Force | Copy-Item -Destination $destination.FullName -Recurse -Force
}
Copy-Item -LiteralPath $dotnet -Destination $target -Force
