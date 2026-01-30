# Creates Synez-Files.zip from the publish folder for uploading to a GitHub Release.
# Run after: dotnet publish "Synez-Backend\Synez Toolkit.csproj" -c Release
# The zip will have a top-level "Synez Files" folder (required for first-run download).

$ErrorActionPreference = "Stop"
$publishDir = Join-Path $PSScriptRoot "Synez-Backend\bin\Release\net10.0\win-x64\publish"
$synezFiles = Join-Path $publishDir "Synez Files"
$outZip = Join-Path $PSScriptRoot "Synez-Files.zip"

if (-not (Test-Path $synezFiles)) {
    Write-Host "Synez Files not found at: $synezFiles"
    Write-Host "Run first: dotnet publish `"Synez-Backend\Synez Toolkit.csproj`" -c Release"
    exit 1
}

if (Test-Path $outZip) { Remove-Item $outZip -Force }
Compress-Archive -Path $synezFiles -DestinationPath $outZip -CompressionLevel Optimal
Write-Host "Created: $outZip"
Write-Host "Upload this file to your GitHub Release as Synez-Files.zip"
