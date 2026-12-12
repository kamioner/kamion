$owner='tile-bialystok-dojlidy-izabelin-s25'
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if($LASTEXITCODE){throw 'heavy'}
try{
 $env:KAMION_OFFLINE='1'
 & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -m pytest -q tests/gis/test_wave_offline.py tests/gis/test_stage_turn_restrictions.py tests/gis/test_seams_0224.py tests/gis/test_seam_z.py tests/gis/test_seam_axis_w10.py tests/gis/test_seam_taper_0275.py *> "$PSScriptRoot/gis.log"
 Get-Content "$PSScriptRoot/gis.log" -Tail 6
}finally{pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner}
