param(
    [string]$Configuration = "Release",
    [string]$Dotnet = ""
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path

if ($Dotnet -eq "") {
    $candidates = @(
        "C:\Users\MEGEN\.workbuddy-ai\tools\dotnet\dotnet.exe",
        "dotnet"
    )
    foreach ($c in $candidates) {
        if ($c -eq "dotnet") { $Dotnet = "dotnet"; break }
        if (Test-Path $c) { $Dotnet = $c; break }
    }
}

Write-Host "Building RepoQoL ($Configuration) with $Dotnet ..."
& $Dotnet build (Join-Path $root "RepoQoL.csproj") -c $Configuration
if ($LASTEXITCODE -ne 0) { throw "Build failed" }

$dll = Join-Path $root "bin\$Configuration\netstandard2.1\RepoQoL.dll"
Write-Host "OK: $dll"
