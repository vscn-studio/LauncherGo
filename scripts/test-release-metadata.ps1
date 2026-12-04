$ErrorActionPreference = 'Stop'
$repository = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'dependency-license-assets.ps1')
function Assert-Equal($Actual, $Expected, [string]$Message) {
    if ($Actual -cne $Expected) { throw "$Message : expected $Expected; got $Actual" }
}
$assets = @{
    libraries = @{}
    targets = @{ 'net11.0' = @{}; 'net11.0/win-x64' = @{} }
}
function Add-Package([string]$Name, [hashtable]$Value, [string]$Target = 'net11.0') {
    $assets.libraries[$Name] = @{ type = 'package' }
    $assets.targets[$Target][$Name] = $Value
}
Add-Package 'Microsoft.NET.ILLink.Tasks/10.0.11' @{ build = @{ 'build/Microsoft.NET.ILLink.Tasks.props' = @{} } }
Add-Package 'CompileOnly/1.0.0' @{ compile = @{ 'ref/net11.0/Test.dll' = @{} } }
Add-Package 'Placeholder/1.0.0' @{ runtime = @{ 'lib/net11.0/_._' = @{} } }
Add-Package 'Serilog/4.3.1' @{ runtime = @{ 'lib/net8.0/Serilog.dll' = @{} } }
Assert-Equal ((Get-ReleaseLicensePackages $assets) -join ',') 'Serilog/4.3.1' 'Build-only SDK packages must not require release inventory entries'

$tempBase = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$testRoot = Join-Path $tempBase ('launchergo-license-test-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $testRoot | Out-Null
try {
    $fixture = Join-Path $testRoot 'project.assets.json'
    $assets | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath $fixture -Encoding utf8NoBOM
    & (Join-Path $PSScriptRoot 'verify-dependency-licenses.ps1') -AssetsFile $fixture
    foreach ($kind in @('runtime','native','runtimeTargets','resource','contentFiles')) {
        $name = "Unlisted-$kind/1.0.0"
        Add-Package $name @{ $kind = @{ 'runtimes/win-x64/lib/test.bin' = @{} } } 'net11.0/win-x64'
        $assets | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath $fixture -Encoding utf8NoBOM
        $failed = $false
        try { & (Join-Path $PSScriptRoot 'verify-dependency-licenses.ps1') -AssetsFile $fixture }
        catch { if ($_.Exception.Message -notlike "*License inventory needs updating: $name*") { throw }; $failed = $true }
        Assert-Equal $failed $true "Unlisted $kind assets must still block releases"
        [void]$assets.libraries.Remove($name)
        [void]$assets.targets['net11.0/win-x64'].Remove($name)
    }
    # The tool name itself is not an exemption if it ever supplies runtime code.
    $assets.targets['net11.0']['Microsoft.NET.ILLink.Tasks/10.0.11'].runtime = @{ 'lib/net11.0/ILLink.dll' = @{} }
    Assert-Equal (@(Get-ReleaseLicensePackages $assets) -contains 'Microsoft.NET.ILLink.Tasks/10.0.11') $true 'Runtime assets must not be skipped by package name'
} finally {
    $resolved = [IO.Path]::GetFullPath($testRoot)
    if (!$resolved.StartsWith([IO.Path]::TrimEndingDirectorySeparator($tempBase) + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase) -or [IO.Path]::GetFileName($resolved) -notlike 'launchergo-license-test-*') { throw 'Unsafe test cleanup path' }
    Remove-Item -LiteralPath $resolved -Recurse -Force
}

$appProject = Join-Path $repository 'LauncherGo.App/LauncherGo.App.csproj'
$metadata = dotnet msbuild $appProject '-getProperty:Version,InformationalVersion'
if ($LASTEXITCODE -ne 0) { throw 'Unable to read launcher version metadata' }
$properties = ($metadata -join "`n" | ConvertFrom-Json).Properties
$appVersion = $properties.Version
Assert-Equal $properties.InformationalVersion $appVersion 'Launcher informational version'
foreach ($language in @('zh-CN', 'en-US')) {
    $notes = Get-Content -LiteralPath (Join-Path $repository "docs/releases/v$appVersion.$language.md") -Raw
    Assert-Equal ($notes.TrimStart().StartsWith("# LauncherGo $appVersion`n") -or $notes.TrimStart().StartsWith("# LauncherGo $appVersion`r`n")) $true "Release notes title ($language)"
}
Write-Output 'PASS release metadata: license inventory, launcher version and bilingual release notes.'
