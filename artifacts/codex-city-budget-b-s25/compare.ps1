param([ValidateSet('A','B')][string[]]$Modes = @('A','B'),
      [ValidateSet('bojary','wygoda')][string[]]$Tiles = @('bojary','wygoda'))
$ErrorActionPreference = 'Stop'
. ./scripts/env.ps1
$owner = 'codex-city-budget-b-s25'
$dest = Join-Path $RepoRoot "artifacts/$owner"
$phone = 'C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN'
foreach ($mode in $Modes) {
    foreach ($tile in $Tiles) {
        $region = "bialystok-$tile"
        $dir = Join-Path $dest "$mode/$tile"
        New-Item -ItemType Directory -Force $dir | Out-Null
        & pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
        if ($LASTEXITCODE) { throw 'Brak slotu' }
        $settings = Join-Path $ProjectPath 'ProjectSettings/QualitySettings.asset'
        $originalSettings = [IO.File]::ReadAllBytes($settings)
        try {
            while (Test-Path $phone) { Start-Sleep 60 }
            $log = Join-Path $dir 'import.log'
            $code = Invoke-UnityBatch -LogFile $log -BuildTarget Win64 -Arguments @(
                '-executeMethod','Game.World.Import.RegionImporter.ImportBatch','-region',$region,
                '-tiers','High','-materialTier','Medium','-cityBudget',$mode)
            if ($code -or !(Select-String $log -Pattern 'IMPORT_RESULT: OK' -Quiet)) { throw "Import: $log" }
            Copy-Item "artifacts/world/budgets/$region-High.txt" $dir
            foreach ($sky in 'clear','overcast') {
                while (Test-Path $phone) { Start-Sleep 60 }
                $qa = @{Scene="World_${region}_High"; Tier='High'; Lighting=$sky; BuildTarget='Win64';
                    Pc=$true; Width=1920; Height=1080; Neighbours='none'; OutputDir="$dir/$sky"}
                if ($tile -eq 'bojary') {
                    $camera = (Get-Content "Data/Regions/$region/generated/control_cameras.json" -Raw |
                        ConvertFrom-Json).cameras | Where-Object id -eq 'route_s0612'
                    $heading = [Math]::Atan2($camera.look_at[0]-$camera.pos[0],$camera.look_at[1]-$camera.pos[1])*180/[Math]::PI
                    $qa.TruckPose = [string]::Format([CultureInfo]::InvariantCulture,'{0},{1},{2}',$camera.pos[0],$camera.pos[1],$heading)
                    $qa.Cameras = 'cab-driver'
                } else { $qa.Cameras = 'roundabout-01-above' }
                & ./scripts/visual-qa.ps1 @qa
                if ($LASTEXITCODE) { throw "Render $mode $tile $sky" }
            }
        } finally {
            [IO.File]::WriteAllBytes($settings, $originalSettings)
            & pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
        }
    }
}
