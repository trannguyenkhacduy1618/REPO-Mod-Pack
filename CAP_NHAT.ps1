$ErrorActionPreference = "Stop"
$repo = "trannguyenkhacduy1618/REPO-Mod-Pack"
$game = $PSScriptRoot
if (-not (Test-Path (Join-Path $game "REPO.exe"))) {
    $candidates = @("C:\Program Files (x86)\Steam\steamapps\common\REPO", "C:\Program Files\Steam\steamapps\common\REPO")
    $found = ""
    foreach ($c in $candidates) { if (Test-Path (Join-Path $c "REPO.exe")) { $found = $c; break } }
    if ($found -eq "") { throw "Khong thay REPO.exe. Hay dat file nay vao thu muc game REPO." }
    $game = $found
}
$proc = Get-Process -Name "REPO" -ErrorAction SilentlyContinue
if ($proc) { throw "REPO.exe dang chay. Hay tat game truoc khi cap nhat." }
Write-Host "Dang kiem tra ban moi tren GitHub..."
$headers = @{ "User-Agent" = "REPO-Mod-Pack-Updater" }
$release = Invoke-RestMethod -Uri "https://api.github.com/repos/$repo/releases/latest" -Headers $headers
$asset = $release.assets | Where-Object { $_.name -like "REPO_GuiBan_*.zip" } | Select-Object -First 1
if ($null -eq $asset) { throw "Khong tim thay file zip trong Release moi nhat." }
$tmp = Join-Path $env:TEMP ("REPO_Update_" + (Get-Date -Format "yyyyMMdd_HHmmss"))
New-Item -ItemType Directory -Force -Path $tmp | Out-Null
$zip = Join-Path $tmp $asset.name
Write-Host "Dang tai $($asset.name) ..."
Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $zip -Headers $headers -UseBasicParsing
$backup = Join-Path $game ("_ModBackup_" + (Get-Date -Format "yyyyMMdd_HHmmss"))
New-Item -ItemType Directory -Force -Path $backup | Out-Null
foreach ($t in @("BepInEx", "winhttp.dll", "doorstop_config.ini", ".doorstop_version")) {
    $p = Join-Path $game $t
    if (Test-Path $p) { Move-Item -Path $p -Destination (Join-Path $backup $t) -Force }
}
Write-Host "Dang giai nen ban moi..."
Expand-Archive -Path $zip -DestinationPath $game -Force
Write-Host ""
Write-Host "CAP NHAT XONG! Mo game de choi."
Write-Host "Ban cu duoc sao luu tai: $backup"
Read-Host "Nhan Enter de dong"
