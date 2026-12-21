$ErrorActionPreference='Stop'
$root='game/Assets/_Project'
$lib='../../../game/Library'
$u='C:/Program Files/Unity/Hub/Editor/6000.3.28f1/Editor/Data'
$dir="$PSScriptRoot/compile"
New-Item $dir -ItemType Directory -Force | Out-Null
Copy-Item "$root/World/Runtime/Procedural/*.cs","$root/Tests/EditMode/KtlFactoryTests.cs","$root/Tests/PlayMode/KtlFactoryPlayTests.cs" $dir
foreach ($src in "World/Runtime","Core","Rendering") {
    $target="$dir/deps/$src"
    New-Item $target -ItemType Directory -Force | Out-Null
    Copy-Item "$root/$src/*" $target -Recurse -Force
}
$refs=@("$u/NetStandard/compat/2.1.0/shims/netfx/mscorlib.dll","$u/NetStandard/ref/2.1.0/netstandard.dll")
$refs+=(Get-ChildItem "$u/Managed/UnityEngine/UnityEngine*.dll").FullName
$refs+='Unity.Burst','Unity.Collections','Unity.RenderPipelines.Universal.Runtime','Unity.RenderPipelines.Core.Runtime','UnityEngine.TestRunner' | ForEach-Object {"$lib/ScriptAssemblies/$_.dll"}
$refs+=(Get-ChildItem "$lib/PackageCache/com.unity.ext.nunit*/net40/unity-custom/nunit.framework.dll").FullName
foreach ($mode in 'player','editor'){
    $symbols='UNITY_STANDALONE_WIN,UNITY_6000_0_OR_NEWER'
    if ($mode -eq 'editor') {
        $symbols+=',UNITY_EDITOR'
        $refs+=(Get-ChildItem "$u/Managed/UnityEngine/UnityEditor*.dll").FullName
    }
    $options=@('/nologo','/langversion:9','/nostdlib','/target:library',"/out:$dir/TileLab.dll","/define:$symbols")
    $options+=$refs | ForEach-Object {'/r:"'+$_+'"'}
    $options+='"'+$dir+'/*.cs"'
    $options+=(Get-ChildItem "$dir/deps" -Recurse -Filter *.cs | Where-Object FullName -NotMatch "Procedural|[\\/]Editor[\\/]") | ForEach-Object {$_.FullName}
    $options | Set-Content "$dir/check.rsp"
    dotnet "C:/Program Files/dotnet/sdk/$(dotnet --version)/Roslyn/bincore/csc.dll" "@$dir/check.rsp"
    if ($LASTEXITCODE) {throw $mode}
    "$mode OK"
}
