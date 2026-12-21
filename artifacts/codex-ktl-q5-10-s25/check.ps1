param([string]$Evidence='C:/Users/matma/Documents/Claude/kamion/artifacts')
$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
$p='game/Assets/_Project/World/Runtime/Procedural'
$files=@("$p/KtlRoot.cs","$p/KtlCover.cs",'game/Assets/_Project/World/Runtime/Streaming/KtlReader.cs',
 'game/Assets/_Project/Environment/Shaders/WorldPBR.shader',
 'game/Assets/_Project/Tests/EditMode/KtlFactoryTests.cs','game/Assets/_Project/Tests/PlayMode/KtlFactoryPlayTests.cs')
$work=Join-Path $PSScriptRoot ('run-'+[guid]::NewGuid())
New-Item -ItemType Directory "$work/copy","$work/q04"|Out-Null
foreach($file in 'Stubs.cs','Probe.cs','check.csproj','seam.patch','q04-cover.patch'){
    Copy-Item "$PSScriptRoot/$file" $work
}
git archive -o "$work/base.tar" 764a752299 @files
git archive -o "$work/root.tar" a5c8a64a03 "$p/KtlRoot.cs"
foreach($name in 'copy','q04'){
    $dest="$work/$name"
    git -C $dest init -q
    if($name -eq 'copy'){
        & "$env:SystemRoot/System32/tar.exe" -xf "$work/base.tar" -C $dest
        git -C $dest apply --check ../seam.patch
        git -C $dest apply ../seam.patch
    }else{
        & "$env:SystemRoot/System32/tar.exe" -xf "$work/root.tar" -C $dest
        git -C $dest apply "$Evidence/codex-ktl-q5-04-s25/factory.patch"
        git -C $dest apply ../q04-cover.patch
        git -C $dest apply --include="$p/KtlRoot.cs" ../seam.patch
    }
}
foreach($mode in 'false','true'){
    "Staged=$mode"
    dotnet build "$work/check.csproj" -p:Staged=$mode -v:q
    dotnet "$work/bin/Debug/net10.0/check.dll" "$Evidence/codex-ktl-q5-07-s25/candidate" "$PSScriptRoot/profiles.txt"
}
