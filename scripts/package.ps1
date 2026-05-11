# Builds the mod in Release config and packages it into a ready-to-publish zip.
# Output: dist/RaceTheSpire-vX.Y.Z.zip
#
# Usage (PowerShell):
#   ./scripts/package.ps1                     # version derived from manifest.json
#   ./scripts/package.ps1 -Version 0.2.0      # override version
#
# Requires:
#   - .NET 9 SDK
#   - STS2_PATH environment variable pointing to data_sts2_windows_x86_64

[CmdletBinding()]
param(
    [string]$Version
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot

if (-not $Version) {
    $manifest = Get-Content -Raw -Path "$root\manifest.json" | ConvertFrom-Json
    $Version = $manifest.version
    if (-not $Version) {
        throw "Version not found in manifest.json"
    }
}

Write-Host "Packaging RaceTheSpire v$Version" -ForegroundColor Cyan

Write-Host "==> dotnet build" -ForegroundColor Yellow
dotnet build "$root\RaceTheSpire.csproj" -c Release
if ($LASTEXITCODE -ne 0) { throw "Build failed" }

$stageDir = "$root\dist\RaceTheSpire"
$distDir = "$root\dist"
if (Test-Path $stageDir) { Remove-Item -Recurse -Force $stageDir }
New-Item -ItemType Directory -Path $stageDir | Out-Null

Copy-Item "$root\manifest.json" "$stageDir\RaceTheSpire.json"
Copy-Item "$root\bin\Release\net9.0\RaceTheSpire.dll" "$stageDir\RaceTheSpire.dll"

$zipPath = "$distDir\RaceTheSpire-v$Version.zip"
if (Test-Path $zipPath) { Remove-Item -Force $zipPath }

Write-Host "==> Creating $zipPath" -ForegroundColor Yellow
Compress-Archive -Path "$stageDir\*" -DestinationPath $zipPath

Remove-Item -Recurse -Force $stageDir

Write-Host ""
Write-Host "Done: $zipPath" -ForegroundColor Green
Write-Host ""
Write-Host "Next steps:"
Write-Host "  1. git tag v$Version && git push --tags"
Write-Host "  2. Go to GitHub -> Releases -> Draft new release"
Write-Host "  3. Choose tag v$Version, upload $zipPath"
