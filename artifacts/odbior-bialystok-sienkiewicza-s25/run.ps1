\bialystok-sienkiewicza='bialystok-sienkiewicza';\odbior-bialystok-sienkiewicza-s25='odbior-bialystok-sienkiewicza-s25';\artifacts/odbior-bialystok-sienkiewicza-s25='artifacts/odbior-bialystok-sienkiewicza-s25';\C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd='C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd';
foreach($p in 'Data/raw/gugik','Data/raw/osm','art-source','docs'){
    if(!(Test-Path "$a/b/$p")){New-Item -ItemType Junction -Path "$a/b/$p" -Target (Resolve-Path $p) | Out-Null}
}
$env:KAMION_OFFLINE='1';$env:PYTHONIOENCODING='utf-8'; pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $t; if($LASTEXITCODE){throw 'slot'};try{& $py -u -B $a/b/tools/worldgen/roads/build_world.py --region $r *> $a/build.log; Get-Content $a/build.log -Tail 12}finally{pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $t}

