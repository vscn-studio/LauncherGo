param(
    [Parameter(Mandatory)][string]$Version,
    [string]$IsccPath = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$Version = $Version -creplace '^v', ''
if ($Version -cnotmatch '^\d+\.\d+\.\d+(-[0-9A-Za-z]+([.-][0-9A-Za-z]+)*)?$') {
    throw "Invalid release version: $Version"
}

$stage = [IO.Directory]::CreateTempSubdirectory('launchergo-win-')
try {
    $payload = Join-Path $stage.FullName 'publish'
    dotnet publish (Join-Path $repo 'LauncherGo.App/LauncherGo.App.csproj') -c Release -r win-x64 --self-contained false `
        -p:LauncherGoHostSelfContained=false -p:LauncherGoHostPublishSingleFile=false -p:Version=$Version `
        -p:InformationalVersion=$Version -p:StripPublishSymbols=true -p:DebugType=None -p:DebugSymbols=false -o $payload
    if ($LASTEXITCODE) { throw 'Windows publish failed.' }

    $dotnetRoot = Split-Path -Parent (Get-Command dotnet -CommandType Application | Select-Object -First 1).Source
    foreach ($notice in @('LICENSE.txt', 'ThirdPartyNotices.txt')) {
        Copy-Item -LiteralPath (Join-Path $dotnetRoot $notice) -Destination $payload -Force
    }
    foreach ($hostName in @('App', 'ServerHost')) {
        if (!(Test-Path -LiteralPath (Join-Path $payload "LauncherGo.$hostName.exe"))) { throw "Missing $hostName executable." }
        $config = Get-Content -Raw -LiteralPath (Join-Path $payload "LauncherGo.$hostName.runtimeconfig.json") | ConvertFrom-Json
        $frameworks = @($config.runtimeOptions.frameworks | Where-Object version -Match '^11\.0\.\d+$')
        foreach ($name in @('Microsoft.NETCore.App', 'Microsoft.AspNetCore.App')) {
            if ($name -notin $frameworks.name) { throw "$hostName must use the shared $name 11.0 runtime." }
        }
    }
    & (Join-Path $PSScriptRoot 'verify-embedded-licenses.ps1') -OutputRoot $payload

    $portable = New-Item -ItemType Directory -Force -Path (Join-Path $repo 'artifacts/portable')
    $installer = New-Item -ItemType Directory -Force -Path (Join-Path $repo 'artifacts/installer')
    $marker = Join-Path $payload 'launchergo-package-kind.txt'
    Set-Content -LiteralPath $marker -Value 'Portable' -Encoding ascii
    Compress-Archive -Path "$payload/*" -DestinationPath (Join-Path $portable.FullName "LauncherGo-portable-$Version-win-x64.zip") -CompressionLevel Optimal -Force

    Set-Content -LiteralPath $marker -Value 'Installer' -Encoding ascii
    & $IsccPath "/DMyAppVersion=$Version" "/DBuildDir=$payload" "/DOutputDir=$($installer.FullName)" (Join-Path $repo 'installer/LauncherGo.iss')
    if ($LASTEXITCODE) { throw 'Inno Setup failed.' }
} finally {
    if ($stage.Parent.FullName -ne [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetTempPath()) -or
        $stage.Name -notlike 'launchergo-win-*') { throw 'Unexpected publish staging path.' }
    Remove-Item -LiteralPath $stage.FullName -Recurse -Force
}
