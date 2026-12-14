$ErrorActionPreference='Stop';$r='bialystok-sienkiewicza';$t="odbior-$r-s25";$a="artifacts/$t";$w="C:\Users\matma\Documents\Claude\kamion";$py="$w\scripts\cli-jobs\wgpy.cmd";
foreach($p in 'Data/Admin','Data/Overrides','Data/Plans','Data/Streaming','Data/raw/gugik','Data/raw/osm','art-source','docs'){
    if(!(Test-Path "$a/b/$p")){New-Item -ItemType Junction -Path "$a/b/$p" -Target (Resolve-Path $p) | Out-Null}
}
$env:KAMION_OFFLINE='1';$env:PYTHONIOENCODING='utf-8'; pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $t; if($LASTEXITCODE){throw 'slot'};try{& $py -u -B $a/b/tools/worldgen/roads/build_world.py --region $r *> $a/build.log; if($LASTEXITCODE){throw "build_world"}; Get-Content $a/build.log -Tail 12}finally{pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $t}

