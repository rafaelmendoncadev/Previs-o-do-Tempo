$ErrorActionPreference = "Stop"

$sourcePath = $PSScriptRoot
$linkPath = "C:\Dev\PrevisaoDoTempo"

if (-not (Test-Path $linkPath)) {
    New-Item -ItemType Directory -Path "C:\Dev" -Force | Out-Null
    cmd /c mklink /J `"$linkPath`" `"$sourcePath`"
    Write-Host "Junction criada: $linkPath -> $sourcePath"
}

Push-Location $linkPath
try {
    dotnet publish PrevisaoDoTempo.csproj `
        -f net10.0-windows10.0.19041.0 `
        -c Release `
        -r win-x64 `
        -p:TargetFrameworks=net10.0-windows10.0.19041.0 `
        -p:PublishReadyToRun=true `
        -p:WindowsPackageType=None `
        --self-contained true
}
finally {
    Pop-Location
}

$publishDir = Join-Path $sourcePath "bin\Release\net10.0-windows10.0.19041.0\win-x64\publish"
if (Test-Path $publishDir) {
    Write-Host "`nPublicacao concluida: $publishDir"
    Get-ChildItem $publishDir -Filter "*.exe" | ForEach-Object { Write-Host "  EXE: $($_.FullName)" }
}
