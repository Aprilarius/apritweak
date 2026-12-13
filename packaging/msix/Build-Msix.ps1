<#
.SYNOPSIS
    Builds ApriTweaker Store Edition (StoreBuild=true) and packages it into a local x64 MSIX using Windows SDK makeappx.exe.
.PARAMETER IdentityName
    Partner Center Package Identity Name (default: Aprilarius.ApriTweaker).
.PARAMETER Publisher
    Partner Center Publisher Distinguished Name (default: CN=AprilariusDev).
.PARAMETER SignDev
    If set, creates/uses a local self-signed dev certificate and signs the resulting MSIX via signtool.exe for sideload testing.
#>
[CmdletBinding()]
param(
    [string]$IdentityName = "ApriSoftware.ApriTweaker",
    [string]$Publisher = "CN=ApriSoftware",
    [switch]$SignDev
)

$ErrorActionPreference = "Stop"

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$propsFile = Join-Path $repoRoot "Directory.Build.props"
[xml]$propsXml = Get-Content $propsFile -Raw
$version3 = ($propsXml.Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1).Trim()
if ([string]::IsNullOrWhiteSpace($version3)) { $version3 = "4.0.1" }
$msixVersion = if ($version3.Split('.').Count -eq 3) { "$version3.0" } else { $version3 }

# Locate Windows SDK makeappx.exe (and signtool.exe)
$makeAppx = Get-ChildItem "C:\Program Files (x86)\Windows Kits\10\bin\*\x64\makeappx.exe" -ErrorAction SilentlyContinue |
    Sort-Object FullName | Select-Object -Last 1 -ExpandProperty FullName
if (-not $makeAppx) {
    throw "Windows SDK makeappx.exe not found. Install Windows 10/11 SDK."
}
$signTool = Join-Path (Split-Path $makeAppx -Parent) "signtool.exe"

# Ensure PNG Store assets exist
$assetsDir = Join-Path $PSScriptRoot "Assets"
if (-not (Test-Path (Join-Path $assetsDir "StoreLogo.png"))) {
    Write-Host "Store PNG assets missing — generating from ApriTweaker.ico..." -ForegroundColor Yellow
    & (Join-Path $PSScriptRoot "Generate-StoreAssets.ps1")
}

$stagingDir = Join-Path $repoRoot "publish\msix-staging"
$outputDir = Join-Path $repoRoot "publish\msix"
if (Test-Path $stagingDir) { Remove-Item $stagingDir -Recurse -Force }
New-Item -ItemType Directory -Path $stagingDir -Force | Out-Null
New-Item -ItemType Directory -Path $outputDir -Force | Out-Null

Write-Host "Publishing ApriTweaker Store Edition (v$msixVersion, win-x64, StoreBuild=true)..." -ForegroundColor Cyan
$uiProj = Join-Path $repoRoot "src\ApriTweaker.UI\ApriTweaker.UI.csproj"
& dotnet publish $uiProj `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:StoreBuild=true `
    -p:PublishSingleFile=false `
    -p:DebugType=none `
    -p:DebugSymbols=false `
    -o $stagingDir
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

# Copy Assets and parameterized Package.appxmanifest into staging
Copy-Item $assetsDir (Join-Path $stagingDir "Assets") -Recurse -Force

$manifestTemplate = Get-Content (Join-Path $PSScriptRoot "Package.appxmanifest") -Raw
[xml]$manifestXml = $manifestTemplate
$manifestXml.Package.Identity.Name = $IdentityName
$manifestXml.Package.Identity.Publisher = $Publisher
$manifestXml.Package.Identity.Version = $msixVersion
$manifestOut = Join-Path $stagingDir "AppxManifest.xml"
$manifestXml.Save($manifestOut)

$msixPath = Join-Path $outputDir "ApriTweaker_${msixVersion}_x64.msix"
if (Test-Path $msixPath) { Remove-Item $msixPath -Force }

Write-Host "Packing MSIX with makeappx.exe..." -ForegroundColor Cyan
& $makeAppx pack /d $stagingDir /p $msixPath /o
if ($LASTEXITCODE -ne 0) {
    throw "makeappx pack failed with exit code $LASTEXITCODE"
}

if ($SignDev) {
    if (-not (Test-Path $signTool)) {
        throw "signtool.exe not found next to makeappx.exe"
    }
    $cert = Get-ChildItem Cert:\CurrentUser\My | Where-Object { $_.Subject -eq $Publisher } | Select-Object -First 1
    if (-not $cert) {
        Write-Host "Creating self-signed dev certificate for $Publisher..." -ForegroundColor Yellow
        $cert = New-SelfSignedCertificate -Type Custom `
            -Subject $Publisher `
            -KeyUsage DigitalSignature `
            -FriendlyName "ApriTweaker Local MSIX Dev Cert" `
            -CertStoreLocation "Cert:\CurrentUser\My" `
            -TextExtension @("2.5.29.37={text}1.3.6.1.5.5.7.3.3")
    }
    Write-Host "Signing MSIX with dev certificate $($cert.Thumbprint)..." -ForegroundColor Cyan
    & $signTool sign /fd SHA256 /sha1 $cert.Thumbprint $msixPath
    if ($LASTEXITCODE -ne 0) {
        throw "signtool failed with exit code $LASTEXITCODE"
    }
}

$fi = Get-Item $msixPath
$hash = (Get-FileHash $fi.FullName -Algorithm SHA256).Hash
Write-Host ""
Write-Host "MSIX package ready:" -ForegroundColor Green
Write-Host ("  Path   : {0}" -f $fi.FullName)
Write-Host ("  Size   : {0:N2} MB" -f ($fi.Length / 1MB))
Write-Host ("  SHA256 : {0}" -f $hash)
