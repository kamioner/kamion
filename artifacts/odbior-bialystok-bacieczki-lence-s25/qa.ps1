param([string]$Pass='przed')
$env:KAMION_ARTIFACTS_DIR=$PSScriptRoot
subst L: "$PSScriptRoot/lab"
if($LASTEXITCODE){throw 'L zajęte'}
try {
 foreach($light in 'clear','overcast'){
 pwsh L:/scripts/visual-qa.ps1 -Scene World_bialystok-bacieczki-lence_High -Tier High -Pc -BuildTarget Win64 -Lighting $light -OutputDir "$PSScriptRoot/$Pass/$light" -Width 1280 -Height 720 *> "$PSScriptRoot/$Pass-$light.txt"
 Get-Content "$PSScriptRoot/$Pass-$light.txt" -Tail 4
 }
} finally {subst L: /D}
