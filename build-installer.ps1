$ErrorActionPreference = "Stop"

$root = $PSScriptRoot
$iscc = "C:\Program Files (x86)\Inno Setup 6\ISCC.exe"

if (-not (Test-Path $iscc)) {
    throw "Inno Setup nao encontrado em: $iscc"
}

$publishDir = Join-Path $root "bin\Release\net10.0-windows10.0.19041.0\win-x64\publish"
if (-not (Test-Path (Join-Path $publishDir "PrevisaoDoTempo.exe"))) {
    Write-Host "Publicacao nao encontrada. Executando build-windows.ps1..."
    & (Join-Path $root "build-windows.ps1")
}

$iconScript = Join-Path $root "scripts\generate-appicon-ico.ps1"
if (Test-Path $iconScript) {
    & $iconScript
}

$distDir = Join-Path $root "dist"
New-Item -ItemType Directory -Path $distDir -Force | Out-Null

& $iscc (Join-Path $root "installer.iss")

Write-Host "`nInstalador gerado:"
Get-ChildItem $distDir -Filter "*.exe" | ForEach-Object { Write-Host "  $($_.FullName)" }
