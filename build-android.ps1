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
    dotnet build PrevisaoDoTempo.csproj -p:BuildAndroid=true -f net10.0-android
}
finally {
    Pop-Location
}
