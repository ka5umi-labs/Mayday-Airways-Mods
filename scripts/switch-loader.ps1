param(
    [Parameter(Mandatory = $true)]
    [ValidateSet("MelonLoader", "BepInEx5", "Vanilla", "Status")]
    [string]$Mode,

    [string]$GameDir = "F:\SteamLibrary\steamapps\common\Mayday Airways"
)

$ErrorActionPreference = "Stop"

$melonProxy = Join-Path $GameDir "version.dll"
$melonDisabled = Join-Path $GameDir "version.dll.disabled"
$bepProxy = Join-Path $GameDir "winhttp.dll"
$bepDisabled = Join-Path $GameDir "winhttp.dll.disabled"

function Show-Status {
    $mOn = Test-Path $melonProxy
    $mOff = Test-Path $melonDisabled
    $bOn = Test-Path $bepProxy
    $bOff = Test-Path $bepDisabled

    Write-Host "GameDir: $GameDir" -ForegroundColor Cyan
    Write-Host ("  MelonLoader (version.dll): " + ($(if ($mOn) { "ENABLED" } elseif ($mOff) { "DISABLED" } else { "NOT INSTALLED" })))
    Write-Host ("  BepInEx 5   (winhttp.dll): " + ($(if ($bOn) { "ENABLED" } elseif ($bOff) { "DISABLED" } else { "NOT INSTALLED" })))
    if ($mOn -and $bOn) {
        Write-Warning "BOTH loaders are currently enabled! Disable one before launching the game."
    }
}

function Set-ProxyState([string]$activePath, [string]$disabledPath, [bool]$enable) {
    if ($enable) {
        if (-not (Test-Path $activePath) -and (Test-Path $disabledPath)) {
            Move-Item $disabledPath $activePath
        }
    }
    else {
        if (Test-Path $activePath) {
            Move-Item $activePath $disabledPath -Force
        }
    }
}

switch ($Mode) {
    "Status" {
        Show-Status
    }
    "MelonLoader" {
        Set-ProxyState $bepProxy $bepDisabled $false
        Set-ProxyState $melonProxy $melonDisabled $true
        Show-Status
    }
    "BepInEx5" {
        Set-ProxyState $melonProxy $melonDisabled $false
        Set-ProxyState $bepProxy $bepDisabled $true
        Show-Status
    }
    "Vanilla" {
        Set-ProxyState $melonProxy $melonDisabled $false
        Set-ProxyState $bepProxy $bepDisabled $false
        Show-Status
    }
}
