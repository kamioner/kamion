param([ValidateSet("B11","B","B3","B31")] [string]$Budget="B11", [switch]$UseImportedBojary)
$ErrorActionPreference="Stop"
. ./scripts/env.ps1
$dir=Join-Path $RepoRoot "artifacts/codex-city-b3-s25"
$stations=[ordered]@{bojary=612; maczka=440; mickiewicza=2038}
foreach ($tile in $stations.Keys) {
    $id="bialystok-$tile"
    if ($Budget -eq "B11" -and $tile -eq "bojary" -and $UseImportedBojary) {continue}
    $log=Join-Path $dir "import-$Budget-$tile.log"
    $code=Invoke-UnityBatch -LogFile $log -Arguments @("-executeMethod","Game.World.Import.RegionImporter.ImportBatch","-region",$id,"-tiers","Low,High","-materialTier","Medium","-cityBudget",$Budget) -BuildTarget Win64
    if ($code -or !(Select-String -Quiet -Path $log -Pattern "IMPORT_RESULT: OK")) {throw "Import $id ($code): $log"}
}
foreach ($tile in $stations.Keys) {
    $id="bialystok-$tile"
    $pts=(Get-Content "Data/Regions/$id/route_start.json" -Raw | ConvertFrom-Json).points_en
    $s=0.0
    for ($i=1; $i -lt $pts.Count; $i++) {
        $p=$pts[$i-1]
        $de=$pts[$i][0]-$p[0]
        $dn=$pts[$i][1]-$p[1]
        $len=[Math]::Sqrt($de*$de+$dn*$dn)
        if ($len -gt 0 -and $s+$len -ge $stations[$tile]) {break}
        $s+=$len
    }
    if ($i -ge $pts.Count) {throw "route_s poza trasa $id"}
    $t=($stations[$tile]-$s)/$len
    $pose=[string]::Format([cultureinfo]::InvariantCulture,"{0:F4},{1:F4},{2:F4}",($p[0]+$de*$t),($p[1]+$dn*$t),([Math]::Atan2($de,$dn)*180/[Math]::PI))
    foreach ($light in "clear","overcast") {
        $label = switch ($Budget) { B11 { "B" } B { "final" } default { $Budget } }
        $out=Join-Path $dir "$label/$tile/$light"
        pwsh scripts/visual-qa.ps1 -Scene "World_${id}_High" -Tier High -Pc -BuildTarget Win64 -Lighting $light -TruckPose $pose -Cameras cab-driver -Width 1920 -Height 1080 -OutputDir $out
        if ($LASTEXITCODE -or !(Test-Path "$out/cab-driver.png")) {throw "Brak kadru $out"}
    }
}
