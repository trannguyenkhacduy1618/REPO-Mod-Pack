param(
    [string]$Repo = "trannguyenkhacduy1618/REPO-Mod-Pack",
    [string]$GameDir = "",
    [switch]$KeepBackup
)

# Friend-side updater: downloads the newest REPO_GuiBan_*.zip from GitHub Releases
# and installs it cleanly. It NEVER starts the game.

$ErrorActionPreference = "Stop"

if ($Repo -match "OWNER/") {
    throw "Hay truyen -Repo `"ten-tai-khoan/ten-repo`" (vi du: -Repo `"duysp/REPO-Mod-Pack`")."
}

function Find-GameDir {
    if ($GameDir -ne "") { return $GameDir }
    $candidates = @(
        "C:\Program Files (x86)\Steam\steamapps\common\REPO",
        "C:\Program Files\Steam\steamapps\common\REPO"
    )
    foreach ($c in $candidates) {
        if (Test-Path (Join-Path $c "REPO.exe")) { return $c }
    }
    throw "Khong tim thay thu muc REPO. Truyen -GameDir `"duong/dan/REPO`"."
}

$game = Find-GameDir
if (-not (Test-Path (Join-Path $game "REPO.exe"))) {
    throw "Khong thay REPO.exe trong: $game"
}

$proc = Get-Process -Name "REPO" -ErrorAction SilentlyContinue
if ($proc) {
    throw "REPO.exe dang chay. Hay tat game truoc khi cap nhat."
}

Write-Host "Dang kiem tra ban moi tren GitHub ($Repo) ..."
$headers = @{ "User-Agent" = "REPO-Mod-Pack-Updater" }
$release = Invoke-RestMethod -Uri "https://api.github.com/repos/$Repo/releases/latest" -Headers $headers
$asset = $release.assets | Where-Object { $_.name -like "REPO_GuiBan_*.zip" } | Select-Object -First 1
if ($null -eq $asset) {
    throw "Khong tim thay file REPO_GuiBan_*.zip trong Release moi nhat."
}

$tmp = Join-Path $env:TEMP ("REPO_Update_" + (Get-Date -Format "yyyyMMdd_HHmmss"))
New-Item -ItemType Directory -Force -Path $tmp | Out-Null
$zip = Join-Path $tmp $asset.name
Write-Host "Dang tai $($asset.name) ($([math]::Round($asset.size / 1MB, 1)) MB) ..."
Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $zip -Headers $headers -UseBasicParsing

$stamp = Get-Date -Format "yyyyMMdd_HHmmss"
$backup = Join-Path $game ("_ModBackup_" + $stamp)
New-Item -ItemType Directory -Force -Path $backup | Out-Null

$targets = @("BepInEx", "winhttp.dll", "doorstop_config.ini", ".doorstop_version")
foreach ($t in $targets) {
    $p = Join-Path $game $t
    if (Test-Path $p) {
        Move-Item -Path $p -Destination (Join-Path $backup $t) -Force
    }
}

Write-Host "Dang giai nen ban moi vao $game ..."
Expand-Archive -Path $zip -DestinationPath $game -Force

Write-Host ""
Write-Host "CAP NHAT XONG: $($asset.name)"
Write-Host "Ban cu duoc sao luu tai: $backup"
if (-not $KeepBackup) {
    Write-Host "Co the xoa thu muc _ModBackup_* sau khi vao game thanh cong."
}
Write-Host "Mo game va kiem tra fingerprint trong BepInEx\LogOutput.log."
