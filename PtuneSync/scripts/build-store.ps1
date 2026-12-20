# Builds the unsigned Microsoft Store package (.msix) for Partner Center.
# The Store signs the package, so it is built with signing off and the identity
# reserved in Partner Center (Package.appxmanifest). Output: AppPackages-store\.
param(
    [string]$Platform = "x64"
)
$ErrorActionPreference = "Stop"

$project = Split-Path -Parent $PSScriptRoot
$outDir = Join-Path $project "AppPackages-store"
$msbuild = "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"
if (!(Test-Path $msbuild)) { throw "MSBuild not found: $msbuild" }

[xml]$manifest = Get-Content (Join-Path $project "Package.appxmanifest") -Raw
$version = $manifest.Package.Identity.Version
# Partner Center rejects a revision other than 0, and never accepts a full name twice.
if ($version -notmatch '^\d+\.\d+\.\d+\.0$') { throw "Version must end with .0 for the Store: $version" }

Write-Host "== PtuneSync Store package $version ($Platform) =="
$env:BuildingFromScript = "true"
Get-ChildItem (Join-Path $project "obj") -Filter *.manifest -Recurse -ErrorAction SilentlyContinue |
    Remove-Item -Force -ErrorAction SilentlyContinue

& $msbuild (Join-Path $project "PtuneSync.csproj") `
    /t:"Restore;Rebuild" `
    /p:Configuration=Release `
    /p:Platform=$Platform `
    /p:GenerateAppxPackageOnBuild=true `
    /p:UapAppxPackageBuildMode=StoreUpload `
    /p:AppxBundle=Always `
    /p:AppxBundlePlatforms=$Platform `
    /p:AppxPackageSigningEnabled=false `
    /p:AppxPackageDir="$outDir\" `
    /p:BuildingFromScript=true `
    /v:m
if ($LASTEXITCODE -ne 0) { throw "Build failed (exit $LASTEXITCODE)" }

$package = Join-Path $outDir "PtuneSync_${version}_Test\PtuneSync_${version}_$Platform.msix"
if (!(Test-Path $package)) { throw "Package not found: $package" }

# Check what Partner Center will see: no signature, the reserved identity, the version.
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::OpenRead($package)
try {
    if ($zip.Entries | Where-Object FullName -eq "AppxSignature.p7x") { throw "Package is signed; the Store package must be unsigned." }
    $reader = New-Object IO.StreamReader(($zip.Entries | Where-Object FullName -eq "AppxManifest.xml").Open())
    [xml]$packed = $reader.ReadToEnd()
    $reader.Close()
} finally {
    $zip.Dispose()
}
$identity = $packed.Package.Identity
if ($identity.Version -ne $version) { throw "Packed version $($identity.Version) differs from $version" }

# A trimmed build disables reflection-based System.Text.Json and breaks every run/* request.
$sizeMb = [math]::Round((Get-Item $package).Length / 1MB, 1)
if ($sizeMb -lt 30) { throw "Package is only $sizeMb MB: check that Release trimming is still off." }

$hash = (Get-FileHash $package -Algorithm SHA256).Hash
Write-Host "== Store package ready =="
Write-Host "Path     : $package"
Write-Host "Identity : $($identity.Name) / $($identity.Publisher) / $($identity.Version) / $($identity.ProcessorArchitecture)"
Write-Host "Size     : $sizeMb MB"
Write-Host "SHA256   : $hash"
