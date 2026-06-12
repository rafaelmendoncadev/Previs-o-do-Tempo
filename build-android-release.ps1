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
        -p:BuildAndroid=true `
        -f net10.0-android `
        -c Release `
        -p:AndroidPackageFormat=apk `
        -p:EmbedAssembliesIntoApk=true `
        -p:AndroidUseFastDeployment=false `
        -p:AndroidUseAssemblyStore=false
}
finally {
    Pop-Location
}

$apkDir = Join-Path $sourcePath "bin\Release\net10.0-android"
if (Test-Path $apkDir) {
    Write-Host "`nAPK(s) gerado(s):"
    Get-ChildItem $apkDir -Recurse -Filter "*.apk" | ForEach-Object { Write-Host "  $($_.FullName)" }
}
