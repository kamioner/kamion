$ErrorActionPreference='Stop'
$n='odbior-bialystok-pieczurki-s25'
$r='bialystok-pieczurki'
$a=$PSScriptRoot
$s="$a/stage"
$base='C:\Users\matma\Documents\Claude\kamion'
$w="$base/scripts/cli-jobs/wgpy.cmd"
function Invoke-Checked([string]$log,[string[]]$argv){
    & $argv[0] @($argv[1..($argv.Length-1)]) *> "$a/$log"
    Get-Content "$a/$log" -Tail 4
    if($LASTEXITCODE){throw $log}
}
function Wait-Phone {while(Test-Path "$base/artifacts/locks/PHONE_RUN"){Start-Sleep 60}}
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $n
if($LASTEXITCODE){throw 'slot'}
try{
    if(!(Test-Path "$s/Data/Regions/$r/generated/far_field_qa.json")){
        Invoke-Checked far.log @($w,'-B',"$s/tools/worldgen/streetscape/far_field.py",'--region',$r)
    }
    Invoke-Checked export.log @($w,'-B',"$s/scripts/export-route.py",'--region',$r)
    Get-PSDrive C | Format-Table Free
    $import="$s/scripts/import-region.ps1"
    (Get-Content $import) -replace "& uv run --project \(Join-Path .*?'tools/worldgen'\)( python)?","& '$w' -B" | Set-Content $import
    Wait-Phone
    Invoke-Checked import.log @('pwsh',$import,'-Region',$r,'-BuildTarget','Win64','-MaterialTier','High')
    foreach($sky in 'clear','overcast'){
        Wait-Phone
        Invoke-Checked "$sky.log" @('pwsh',"$s/scripts/visual-qa.ps1",'-BuildTarget','Win64','-Scene','WorldC','-Tier','High','-Lighting',$sky,'-OutputDir',"$a/$sky",'-Cameras','szew_w_42pp,szew_w_sulika,szew_s,szew_e,szew_n,sulika_komunalna,komunalna_42pp')
    }
}finally{pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $n}
