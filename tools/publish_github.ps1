param(
    [string]$RepoName = "REPO-Mod-Pack",
    [string]$Owner = "",
    [string]$Token = $env:GITHUB_TOKEN,
    [switch]$Private
)

# First-time publisher: creates the GitHub repo (if needed), pushes main and
# creates/updates Release v4 with the zip asset. Requires a token with repo scope.
# This script never launches the game.

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)

if ([string]::IsNullOrWhiteSpace($Token)) {
    throw "Thieu GITHUB_TOKEN. Tao Personal Access Token (scope repo) roi dat: `$env:GITHUB_TOKEN = `"ghp_...`""
}

$api = "https://api.github.com"
$headers = @{
    "Authorization" = "Bearer $Token"
    "Accept"        = "application/vnd.github+json"
    "User-Agent"    = "REPO-Mod-Pack-Publisher"
}

if ($Owner -eq "") {
    $me = Invoke-RestMethod -Uri "$api/user" -Headers $headers
    $Owner = $me.login
}

$full = "$Owner/$RepoName"
Write-Host "GitHub repo: $full"

$exists = $true
try {
    Invoke-RestMethod -Uri "$api/repos/$full" -Headers $headers | Out-Null
} catch {
    $exists = $false
}

if (-not $exists) {
    $body = @{
        name        = $RepoName
        description = "R.E.P.O. mod pack (RepoQoL + AlwaysMap + LateJoinSimple...) - v4"
        private     = [bool]$Private
        has_issues  = $true
    } | ConvertTo-Json
    Write-Host "Dang tao repo moi ..."
    Invoke-RestMethod -Uri "$api/user/repos" -Method Post -Headers $headers -Body $body -ContentType "application/json" | Out-Null
}

# Fill the real owner/repo into docs/scripts before committing.
$utf8 = New-Object System.Text.UTF8Encoding($false)
$readme = Join-Path $repoRoot "README.md"
if (Test-Path $readme) {
    $c = [System.IO.File]::ReadAllText($readme)
    $c = $c.Replace("OWNER/REPO-Mod-Pack", $full)
    [System.IO.File]::WriteAllText($readme, $c, $utf8)
}
$upd = Join-Path $repoRoot "tools\update_from_github.ps1"
if (Test-Path $upd) {
    $c = [System.IO.File]::ReadAllText($upd)
    $c = $c.Replace("OWNER/REPO-Mod-Pack", $full)
    [System.IO.File]::WriteAllText($upd, $c, $utf8)
}

# Git init/commit if needed
Push-Location $repoRoot
try {
    if (-not (Test-Path (Join-Path $repoRoot ".git"))) {
        git init -b main | Out-Null
        git config user.name "REPO Mod Pack"
        git config user.email "repo-mod-pack@users.noreply.github.com"
        git add -A
        git commit -m "REPO Mod Pack v4 (16/12/2026)" | Out-Null
    }
    $status = git status --porcelain
    if ($status) {
        git add -A
        git commit -m "Update REPO Mod Pack" | Out-Null
    }

    Write-Host "Dang push len GitHub ..."
    $pushUrl = "https://x-access-token:$Token@github.com/$full.git"
    git remote remove origin 2>$null | Out-Null
    git remote add origin "https://github.com/$full.git"
    git push $pushUrl "main:main" --force | Out-Null
    git tag -f v4 | Out-Null
    git push $pushUrl "refs/tags/v4" --force | Out-Null
} finally {
    Pop-Location
}

# Release + asset upload
$version = Get-Content (Join-Path $repoRoot "VERSION.json") -Raw | ConvertFrom-Json
$zipPath = Join-Path $repoRoot ("dist\" + $version.zip)
if (-not (Test-Path $zipPath)) { throw "Khong thay file zip: $zipPath" }

$tag = "v4"
$release = $null
try {
    $release = Invoke-RestMethod -Uri "$api/repos/$full/releases/tags/$tag" -Headers $headers
} catch {
    $releaseBody = @{
        tag_name   = $tag
        name       = "REPO Mod Pack v4 (16/12/2026)"
        body       = "Ban v4: RepoQoL 3.0.0, minimap goc tren trai net cao, cosmic box tren minimap + ban do lon, bo chu goc trai. Fingerprint: $($version.fingerprint)"
        draft      = $false
        prerelease = $false
    } | ConvertTo-Json
    $release = Invoke-RestMethod -Uri "$api/repos/$full/releases" -Method Post -Headers $headers -Body $releaseBody -ContentType "application/json"
}

# Remove old asset with same name if re-running
$oldAssets = Invoke-RestMethod -Uri "$api/repos/$full/releases/$($release.id)/assets" -Headers $headers
foreach ($a in $oldAssets) {
    if ($a.name -eq $version.zip) {
        Invoke-RestMethod -Uri "$api/repos/$full/releases/assets/$($a.id)" -Method Delete -Headers $headers | Out-Null
    }
}

$uploadHeaders = @{
    "Authorization" = "Bearer $Token"
    "Accept"        = "application/vnd.github+json"
    "User-Agent"    = "REPO-Mod-Pack-Publisher"
    "Content-Type"  = "application/zip"
}
$uploadUrl = "https://uploads.github.com/repos/$full/releases/$($release.id)/assets?name=$($version.zip)"
Write-Host "Dang upload $($version.zip) ..."
Invoke-RestMethod -Uri $uploadUrl -Method Post -Headers $uploadHeaders -InFile $zipPath | Out-Null

Write-Host ""
Write-Host "XONG: https://github.com/$full"
Write-Host "Release: https://github.com/$full/releases/tag/v4"
Write-Host "Ban be cap nhat bang:"
Write-Host "  powershell -ExecutionPolicy Bypass -File tools\update_from_github.ps1 -Repo `"$full`""
