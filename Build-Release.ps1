param(
    [Parameter(Mandatory = $true)]
    [ValidateSet("Steam", "Store")]
    [string]$Mode,
    [string]$CertificateThumbprint
)

$ErrorActionPreference = "Stop"
$project = Join-Path $PSScriptRoot "LittleDeliveryFocus.csproj"
$framework = "net10.0-windows10.0.19041.0"

if ($Mode -eq "Steam") {
    $output = Join-Path $PSScriptRoot "artifacts\steam"
    dotnet publish $project -c Release -f $framework --self-contained true `
        -p:RuntimeIdentifierOverride=win-x64 `
        -p:WindowsPackageType=None -p:WindowsAppSDKSelfContained=true -o $output
    if ($LASTEXITCODE -ne 0) {
        throw "Steam build failed with exit code $LASTEXITCODE."
    }

    Write-Output "Steam build ready in: $output"
    Write-Output "Upload this folder with SteamPipe and set LittleDeliveryFocus.exe as the launch executable."
    exit 0
}

$manifest = Join-Path $PSScriptRoot "Platforms\Windows\Package.appxmanifest"
$manifestText = Get-Content -Raw $manifest
if ($manifestText.Contains("PackageIdentityPlaceholder") -or $manifestText.Contains("PublisherPlaceholder")) {
    throw "Set Identity Name and Publisher in Platforms\Windows\Package.appxmanifest to the exact values from Partner Center before building for Microsoft Store."
}
if ([string]::IsNullOrWhiteSpace($CertificateThumbprint)) {
    throw "Pass -CertificateThumbprint with the thumbprint of the signing certificate matching the Partner Center Publisher identity."
}

dotnet publish $project -c Release -f $framework `
    -p:RuntimeIdentifierOverride=win-x64 -p:WindowsPackageType=MSIX `
    -p:GenerateAppxPackageOnBuild=true -p:AppxPackageSigningEnabled=true `
    "-p:PackageCertificateThumbprint=$CertificateThumbprint"
if ($LASTEXITCODE -ne 0) {
    throw "Microsoft Store package build failed with exit code $LASTEXITCODE."
}

$packages = Get-ChildItem (Join-Path $PSScriptRoot "bin\Release") -Recurse -Filter "*.msix" |
    Select-Object -ExpandProperty FullName
if (-not $packages) {
    throw "Build completed but no .msix package was found under bin\Release."
}

Write-Output "Microsoft Store package(s):"
$packages | ForEach-Object { Write-Output $_ }
Write-Output "Upload the package through Partner Center after completing its identity, signing, and store listing setup."
