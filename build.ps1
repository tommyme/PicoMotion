param([string]$b='D:\games\BSManager\BSInstances\1.40.8')
Set-Location $PSScriptRoot
$m="$b\Beat Saber_Data\Managed"
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /optimize+ /out:PoseReader.exe Reader.cs
if($LASTEXITCODE){throw 'compile failed'}
$ErrorActionPreference='Stop';$refs=foreach($name in "mscorlib","netstandard","System","System.Core","IPA.Loader","UnityEngine.CoreModule","Unity.TextMeshPro","UnityEngine.UI","UnityEngine.UIModule","UnityEngine.JSONSerializeModule","Zenject","Main","HMUI"){"/reference:$m\$name.dll"}
dotnet "$env:ProgramFiles\dotnet\sdk\8.0.302\Roslyn\bincore\csc.dll" /nologo /unsafe /nostdlib /target:library /optimize+ /out:PicoMotion.dll /resource:manifest.json,PicoMotion.manifest.json "/reference:$b\Libs\0Harmony.dll" @refs "/reference:$b\Plugins\OpenXRFeatureManager.dll" "/reference:$m\Unity.XR.OpenXR.dll" "/reference:$b\Libs\FinalIK.dll" /resource:Menu.bsml,PicoMotion.Menu.bsml "/reference:$b\Plugins\BSML.dll" Calibration.cs Panel.cs Bridge.cs Measure.cs Native.cs Feed.cs Driver.cs LipFilter.cs Knees.cs
if($LASTEXITCODE){throw 'compile failed'}



