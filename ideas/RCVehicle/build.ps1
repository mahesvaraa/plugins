param()

$baseDir = Split-Path -Parent $MyInvocation.MyCommand.Definition
$megaPunchDir = Join-Path (Split-Path -Parent $baseDir) "MegaPunch"
$assemblyCSharp = Join-Path $megaPunchDir "obj\Debug\netstandard2.1\PublicizedAssemblies\Assembly-CSharp.3E12F95A6B28614483FF4579D6173D24\Assembly-CSharp.dll"

$cscArgs = @(
    "/noconfig",
    "/unsafe+",
    "/checked-",
    "/nowarn:1701,1702",
    "/fullpaths",
    "/nostdlib+",
    "/platform:x64",
    "/errorreport:prompt",
    "/warn:4",
    "/define:TRACE;DEBUG;NETSTANDARD;NETSTANDARD2_1",
    "/highentropyva+",
    "/reference:C:\Users\danil\.nuget\packages\lib.harmony.ref\2.3.3\ref\netstandard2.0\0Harmony.dll",
    "/reference:C:\Users\danil\.nuget\packages\microsoft.bcl.asyncinterfaces\8.0.0\lib\netstandard2.1\Microsoft.Bcl.AsyncInterfaces.dll",
    "/reference:C:\Users\danil\.nuget\packages\microsoft.extensions.configuration.abstractions\8.0.0\lib\netstandard2.0\Microsoft.Extensions.Configuration.Abstractions.dll",
    "/reference:C:\Users\danil\.nuget\packages\microsoft.extensions.configuration.binder\8.0.1\lib\netstandard2.0\Microsoft.Extensions.Configuration.Binder.dll",
    "/reference:C:\Users\danil\.nuget\packages\microsoft.extensions.configuration\8.0.0\lib\netstandard2.0\Microsoft.Extensions.Configuration.dll",
    "/reference:C:\Users\danil\.nuget\packages\microsoft.extensions.dependencyinjection.abstractions\8.0.1\lib\netstandard2.1\Microsoft.Extensions.DependencyInjection.Abstractions.dll",
    "/reference:C:\Users\danil\.nuget\packages\microsoft.extensions.dependencyinjection\8.0.0\lib\netstandard2.1\Microsoft.Extensions.DependencyInjection.dll",
    "/reference:C:\Users\danil\.nuget\packages\microsoft.extensions.logging.abstractions\8.0.1\lib\netstandard2.0\Microsoft.Extensions.Logging.Abstractions.dll",
    "/reference:C:\Users\danil\.nuget\packages\microsoft.extensions.logging\8.0.0\lib\netstandard2.1\Microsoft.Extensions.Logging.dll",
    "/reference:C:\Program Files\dotnet\packs\NETStandard.Library.Ref\2.1.0\ref\netstandard2.1\mscorlib.dll",
    "/reference:C:\Program Files\dotnet\packs\NETStandard.Library.Ref\2.1.0\ref\netstandard2.1\netstandard.dll",
    "/reference:C:\Users\danil\.nuget\packages\openmod.api\3.8.10\lib\netstandard2.1\OpenMod.API.dll",
    "/reference:C:\Users\danil\.nuget\packages\openmod.core\3.8.10\lib\netstandard2.1\OpenMod.Core.dll",
    "/reference:C:\Users\danil\.nuget\packages\openmod.unityengine\3.8.10\lib\netstandard2.1\OpenMod.UnityEngine.dll",
    "/reference:C:\Users\danil\.nuget\packages\openmod.unturned\3.8.10\lib\netstandard2.1\OpenMod.Unturned.dll",
    "/reference:C:\Users\danil\.nuget\packages\openmod.unturned.redist\3.23.12.3\lib\net461\SDG.NetPak.Runtime.dll",
    "/reference:C:\Users\danil\.nuget\packages\openmod.unturned.redist\3.23.12.3\lib\net461\SDG.NetTransport.dll",
    "/reference:C:\Users\danil\.nuget\packages\openmod.unturned.redist\3.23.12.3\lib\net461\com.rlabrecque.steamworks.net.dll",
    "/reference:C:\Users\danil\.nuget\packages\openmod.unitask\2021.2.4.1\lib\netstandard2.1\UniTask.dll",
    "/reference:C:\Users\danil\.nuget\packages\openmod.unityengine.redist\2021.3.29.1\lib\netstandard2.1\UnityEngine.CoreModule.dll",
    "/reference:C:\Users\danil\.nuget\packages\openmod.unityengine.redist\2021.3.29.1\lib\netstandard2.1\UnityEngine.dll",
    "/reference:C:\Users\danil\.nuget\packages\openmod.unityengine.redist\2021.3.29.1\lib\netstandard2.1\UnityEngine.PhysicsModule.dll",
    "/reference:C:\Users\danil\.nuget\packages\openmod.unityengine.redist\2021.3.29.1\lib\netstandard2.1\UnityEngine.VehiclesModule.dll",
    "/reference:$assemblyCSharp",
    "/debug+",
    "/debug:portable",
    "/optimize-",
    "/out:$baseDir\bin\Debug\netstandard2.1\RCVehicle.dll",
    "/resource:$baseDir\config.yaml,RCVehicle.config.yaml",
    "/resource:$baseDir\openmod.plugin.yaml,RCVehicle.openmod.plugin.yaml",
    "/target:library",
    "/langversion:latest",
    "$baseDir\RCVehicleConfiguration.cs",
    "$baseDir\RCVehicleController.cs",
    "$baseDir\RCVehiclePlugin.cs",
    "$baseDir\CommandRC.cs"
)

$outDir = Join-Path $baseDir "bin\Debug\netstandard2.1"
if (-not (Test-Path $outDir)) {
    New-Item -ItemType Directory -Path $outDir -Force | Out-Null
}

$cscPath = "C:\Program Files\dotnet\sdk\6.0.428\Roslyn\bincore\csc.dll"
& dotnet exec $cscPath $cscArgs
