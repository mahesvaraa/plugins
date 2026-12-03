# Build script for BarricadeGun OpenMod plugin

$ErrorActionPreference = "Stop"

Write-Host "Compiling BarricadeGun.dll..." -ForegroundColor Cyan

$cscPath = "C:\Program Files\dotnet\sdk\6.0.428\Roslyn\bincore\csc.dll"
if (-not (Test-Path $cscPath)) {
    # Search for available csc.dll in dotnet sdk
    $csc = Get-ChildItem -Path "C:\Program Files\dotnet\sdk" -Filter "csc.dll" -Recurse | Select-Object -First 1
    if ($csc) {
        $cscPath = $csc.FullName
    } else {
        throw "Could not find csc.dll"
    }
}

New-Item -ItemType Directory -Force -Path "bin\Debug\netstandard2.1" | Out-Null

& dotnet exec "$cscPath" "@build.rsp"

if ($LASTEXITCODE -eq 0) {
    Write-Host "Build SUCCESSFUL!" -ForegroundColor Green
    Get-Item "bin\Debug\netstandard2.1\BarricadeGun.dll" | Select-Object Name, Length, LastWriteTime
} else {
    Write-Host "Build FAILED with exit code $LASTEXITCODE" -ForegroundColor Red
    exit $LASTEXITCODE
}
