param()

$baseDir = $PSScriptRoot
$outDir = Join-Path $baseDir "bin\Debug\netstandard2.1"
if (-not (Test-Path $outDir)) {
    New-Item -ItemType Directory -Path $outDir -Force | Out-Null
}

$cscPath = "C:\Program Files\dotnet\sdk\6.0.428\Roslyn\bincore\csc.dll"
$rspPath = Join-Path $baseDir "compile.rsp"

dotnet exec $cscPath "@$rspPath"

if ($LASTEXITCODE -eq 0) {
    Write-Host "Build succeeded: $(Join-Path $outDir 'LootableFurniture.dll')" -ForegroundColor Green
} else {
    Write-Host "Build failed!" -ForegroundColor Red
}
