# Uruchamiać z katalogu worktree, po zajęciu slotu heavy.
$ErrorActionPreference = 'Stop'
$exe = (Resolve-Path '../regen-wave-18-s25/artifacts/win/kamion-0.1.0-b48e83a0b6-dirty-regions/Kamion.exe').Path
$root = (Resolve-Path 'artifacts/codex-pc-low-ab-s25/kadry').Path
foreach ($id in 'High-clear-przed','High-overcast-przed','A','B','C','High-clear-po','High-overcast-po') {
    $dir = (New-Item -Force -ItemType Directory "$root/$id").FullName
    $tier = 'High'
    $fps = 60
    $extra = @()
    $weather = 'clear'
    $shotTime = 14
    $quitTime = 17
    if ($id.StartsWith('High-overcast')) { $weather = 'overcast' }
    if ($id.Length -eq 1) {
        $tier = 'Low'
        $fps = 30
        $shotTime = 10
        $quitTime = 32
        $extra = @('-autopilot','route','-speed','40','-shot_every','1')
        if ($id -eq 'B') { $extra += @('-rq_lod','0.75','-rq_far','1200') }
        if ($id -eq 'C') { $extra += @('-rq_lod','0.5','-rq_far','900') }
    }
    $options = @('-scene','bialystok-bojary','-route_s','612','-cam','cab','-tier',$tier,'-fps',$fps,'-lighting',$weather,
        '-screen-width','1920','-screen-height','1080','-screen-fullscreen','1','-window-mode','borderless',
        '-shot',"$dir/cab.png",'-logFile',"$dir/Player.log",'-shot_t',$shotTime,'-quit_t',$quitTime) + $extra
    $options | ConvertTo-Json | Set-Content "$dir/arguments.json"
    & $exe @options | Out-Null
    if ($LASTEXITCODE -ne 0 -or !(Test-Path "$dir/cab.png")) { throw "Brak kadru $id" }
}
