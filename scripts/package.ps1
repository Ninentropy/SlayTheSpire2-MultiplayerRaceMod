# Builds the mod in Release config and packages it into a ready-to-publish zip.
# Output: dist/sts2_4v4_mod-vX.Y.Z.zip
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

# Read version from manifest.json if not provided
if (-not $Version) {
    $manifest = Get-Content -Raw -Path "$root\manifest.json" | ConvertFrom-Json
    $Version = $manifest.version
    if (-not $Version) {
        throw "Version not found in manifest.json"
    }
}

Write-Host "Packaging sts2_4v4_mod v$Version" -ForegroundColor Cyan

# 1. Build
Write-Host "==> dotnet build" -ForegroundColor Yellow
dotnet build "$root\sts2_4v4_mod.csproj" -c Release
if ($LASTEXITCODE -ne 0) { throw "Build failed" }

# 2. Stage files
$stageDir = "$root\dist\sts2_4v4_mod"
$distDir = "$root\dist"
if (Test-Path $stageDir) { Remove-Item -Recurse -Force $stageDir }
New-Item -ItemType Directory -Path $stageDir | Out-Null

Copy-Item "$root\manifest.json" "$stageDir\sts2_4v4_mod.json"
Copy-Item "$root\bin\Release\net9.0\sts2_4v4_mod.dll" "$stageDir\sts2_4v4_mod.dll"

# 3. Zip
$zipPath = "$distDir\sts2_4v4_mod-v$Version.zip"
if (Test-Path $zipPath) { Remove-Item -Force $zipPath }

Write-Host "==> Creating $zipPath" -ForegroundColor Yellow
Compress-Archive -Path "$stageDir\*" -DestinationPath $zipPath

# 4. Cleanup
Remove-Item -Recurse -Force $stageDir

Write-Host ""
Write-Host "Done: $zipPath" -ForegroundColor Green
Write-Host ""
Write-Host "Next steps:"
Write-Host "  1. git tag v$Version && git push --tags"
Write-Host "  2. Go to GitHub -> Releases -> Draft new release"
Write-Host "  3. Choose tag v$Version, upload $zipPath"