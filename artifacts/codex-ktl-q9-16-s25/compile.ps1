$ErrorActionPreference='Stop'
$d=$PSScriptRoot
$unity='C:/Program Files/Unity/Hub/Editor/6000.3.28f1/Editor/Data'
$lib='C:/Users/matma/Documents/Claude/kamion/game/Library'
$csc='C:/Program Files/dotnet/sdk/10.0.404/Roslyn/bincore/csc.dll'
$world='game/Assets/_Project/World/Runtime'
$refs=@("$unity/NetStandard/ref/2.1.0/netstandard.dll")
$refs+=(Get-ChildItem "$unity/Managed/UnityEngine/UnityEngine*.dll").FullName
$refs+='Unity.Burst','Unity.Collections','Unity.RenderPipelines.Universal.Runtime','Unity.RenderPipelines.Core.Runtime' | ForEach-Object {"$lib/ScriptAssemblies/$_.dll"}
function CompileAssembly($name,$sources,$dependencies) {
    $out="$d/$name.dll"
    $options=@('/nologo','/langversion:9','/nostdlib','/target:library',"/out:$out","/define:$symbols")
    $options+=($refs+$dependencies) | ForEach-Object {'/r:"'+$_+'"'}
    $options+=$sources | ForEach-Object {'"'+$_.FullName+'"'}
    $options | Set-Content "$d/check.rsp"
    dotnet $csc "@$d/check.rsp"
    if ($LASTEXITCODE) {throw $name}
    "$symbols $name OK"
}
foreach ($mode in 'player','editor') {
    $symbols='UNITY_STANDALONE_WIN,UNITY_6000_0_OR_NEWER'
    if ($mode -eq 'editor') {
        $symbols+=',UNITY_EDITOR'
        $refs+=(Get-ChildItem "$unity/Managed/UnityEngine/UnityEditor*.dll").FullName
    }
    CompileAssembly Game.Core (Get-ChildItem game/Assets/_Project/Core -Recurse -Filter *.cs) @()
    CompileAssembly Game.Rendering (Get-ChildItem game/Assets/_Project/Rendering -Recurse -Filter *.cs | Where-Object FullName -NotMatch '[\\/]Editor[\\/]') @("$d/Game.Core.dll")
    $refs+=@("$d/Game.Core.dll","$d/Game.Rendering.dll")
    CompileAssembly Game.World (Get-ChildItem $world -Recurse -Filter *.cs | Where-Object FullName -NotMatch 'Procedural') @()
    CompileAssembly TileLab (Get-ChildItem "$world/Procedural/*.cs") @("$d/Game.World.dll")
    $refs=$refs[0..($refs.Count-3)]
}

$refs+="$unity/NetStandard/compat/2.1.0/shims/netfx/mscorlib.dll"
$nunit=(Get-ChildItem "$lib/PackageCache/com.unity.ext.nunit*/net40/unity-custom/nunit.framework.dll" | Select-Object -First 1).FullName
foreach ($mode in 'PlayMode','EditMode') {
    if ($mode -eq 'EditMode') { $refs+="$d/Game.Tests.PlayMode.dll" }
    CompileAssembly "Game.Tests.$mode" (Get-ChildItem "game/Assets/_Project/Tests/$mode/KtlFactory*.cs") @("$d/Game.World.dll","$d/Game.Core.dll","$d/Game.Rendering.dll",$nunit,"$lib/ScriptAssemblies/UnityEngine.TestRunner.dll")
}

