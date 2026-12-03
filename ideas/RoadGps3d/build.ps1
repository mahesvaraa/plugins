param()

if (-not (Test-Path "bin\Debug\netstandard2.1")) {
    New-Item -ItemType Directory -Path "bin\Debug\netstandard2.1" -Force | Out-Null
}

$cscPath = "C:\Program Files\dotnet\sdk\6.0.428\Roslyn\bincore\csc.dll"
& dotnet exec $cscPath "@compile.rsp"
