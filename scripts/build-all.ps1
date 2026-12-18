param(
    [string]$Configuration = "Release",
    [string]$GameDir = "F:\SteamLibrary\steamapps\common\Mayday Airways",
    [string]$Project = "",
    [switch]$DeployMelon,
    [switch]$DeployBepInEx
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$distDir = Join-Path $repoRoot "dist"
if (-not (Test-Path $distDir)) { New-Item -ItemType Directory -Path $distDir | Out-Null }

# Locate dotnet CLI (PATH or user-local ~/.dotnet)
$dotnet = (Get-Command dotnet -ErrorAction SilentlyContinue).Source
$userDotnet = Join-Path $env:USERPROFILE ".dotnet\dotnet.exe"
if (Test-Path $userDotnet) {
    $sdks = & $userDotnet --list-sdks 2>$null
    if ($sdks) { $dotnet = $userDotnet }
}
if (-not $dotnet) {
    throw "dotnet CLI not found. Install .NET 8 or .NET 10 SDK first."
}
$installedSdks = & $dotnet --list-sdks 2>$null
if (-not $installedSdks) {
    throw "No .NET SDK found on '$dotnet'. Install Microsoft.DotNet.SDK.10 (or .8) first."
}

Write-Host "Using dotnet: $dotnet" -ForegroundColor Cyan

# Discover mod projects
$projects = Get-ChildItem -Path (Join-Path $repoRoot "src") -Filter "*.csproj" -Recurse | Where-Object {
    [string]::IsNullOrEmpty($Project) -or $_.BaseName -like "*$Project*"
}
if ($projects.Count -eq 0) {
    throw "No .csproj files matched under src/."
}

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

function New-CleanZip {
    param([string]$SourceDir, [string]$DestZip)
    if (Test-Path $DestZip) { Remove-Item -Force $DestZip }
    $basePath = (Resolve-Path $SourceDir).Path.TrimEnd('\', '/')
    $archive = [System.IO.Compression.ZipFile]::Open($DestZip, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($file in (Get-ChildItem -Path $basePath -File -Recurse)) {
            $rel = $file.FullName.Substring($basePath.Length + 1).Replace('\', '/')
            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                $archive, $file.FullName, $rel, [System.IO.Compression.CompressionLevel]::Optimal
            ) | Out-Null
        }
    }
    finally {
        $archive.Dispose()
    }
}

foreach ($proj in $projects) {
    $projDir = $proj.Directory.FullName
    $asmName = $proj.BaseName
    $manifestPath = Join-Path $projDir "manifest.json"
    $version = "1.0.0"
    $pkgId = $asmName.ToLowerInvariant().Replace(".", "-")
    if (Test-Path $manifestPath) {
        $manifest = Get-Content $manifestPath -Raw | ConvertFrom-Json
        if ($manifest.version) { $version = $manifest.version }
        if ($manifest.id) { $pkgId = $manifest.id }
    }

    foreach ($loader in @("MelonLoader", "BepInEx5")) {
        Write-Host "`n==> Building $asmName [$loader | $Configuration]..." -ForegroundColor Yellow
        & $dotnet build $proj.FullName -c $Configuration -p:ModLoader=$loader -p:GameDir="$GameDir"
        if ($LASTEXITCODE -ne 0) {
            throw "Build failed for $asmName ($loader)."
        }

        $dllPath = Join-Path $projDir "bin\$Configuration\$loader\$asmName.dll"
        if (-not (Test-Path $dllPath)) {
            throw "Expected output DLL missing: $dllPath"
        }

        $stageDir = Join-Path $distDir "_stage_${asmName}_${loader}"
        if (Test-Path $stageDir) { Remove-Item -Recurse -Force $stageDir }
        New-Item -ItemType Directory -Path $stageDir | Out-Null

        if ($loader -eq "MelonLoader") {
            $modsSub = Join-Path $stageDir "Mods"
            New-Item -ItemType Directory -Path $modsSub | Out-Null
            Copy-Item $dllPath -Destination $modsSub
            if (Test-Path $manifestPath) {
                Copy-Item $manifestPath -Destination $stageDir
            }

            $outPkg = Join-Path $distDir "$asmName-v$version-MelonLoader.maydaymod"
            $outNexusZip = Join-Path $distDir "$asmName-v$version-MelonLoader.zip"
            New-CleanZip -SourceDir $stageDir -DestZip $outPkg
            Copy-Item $outPkg -Destination $outNexusZip -Force
            Write-Host "  Packaged: $outPkg" -ForegroundColor Green
            Write-Host "  Packaged (Nexus): $outNexusZip" -ForegroundColor Green

            if ($DeployMelon) {
                $targetPkgDir = Join-Path $GameDir "Mods\MaydayPkg.$pkgId"
                $targetModsDir = Join-Path $targetPkgDir "Mods"
                New-Item -ItemType Directory -Force -Path $targetModsDir | Out-Null
                Copy-Item $dllPath -Destination $targetModsDir -Force
                if (Test-Path $manifestPath) {
                    Copy-Item $manifestPath -Destination $targetPkgDir -Force
                }
                Write-Host "  Deployed to local MelonLoader: $targetPkgDir" -ForegroundColor Cyan
            }
        }
        else {
            $pluginsSub = Join-Path $stageDir "BepInEx\plugins\$asmName"
            New-Item -ItemType Directory -Path $pluginsSub | Out-Null
            Copy-Item $dllPath -Destination $pluginsSub

            $outZip = Join-Path $distDir "$asmName-v$version-BepInEx5.zip"
            New-CleanZip -SourceDir $stageDir -DestZip $outZip
            Write-Host "  Packaged: $outZip" -ForegroundColor Green

            if ($DeployBepInEx) {
                $targetDir = Join-Path $GameDir "BepInEx\plugins\$asmName"
                New-Item -ItemType Directory -Force -Path $targetDir | Out-Null
                Copy-Item $dllPath -Destination $targetDir -Force
                Write-Host "  Deployed to local BepInEx: $targetDir" -ForegroundColor Cyan
            }
        }

        Remove-Item -Recurse -Force $stageDir
    }
}

Write-Host "`nAll builds & packages completed successfully!" -ForegroundColor Green
