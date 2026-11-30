$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/reimport-files.ps1"
. "$PSScriptRoot/reimport-worktrees.ps1"

function Assert-Fixture([bool]$Condition, [string]$Description) {
    if (-not $Condition) { throw "Fixture FAIL: $Description" }
    Write-Host "PASS $Description"
}

$tiles = @(1..54 | ForEach-Object { "tile-$_" })
$sizes = @{}
foreach ($tile in $tiles) { $sizes[$tile] = 10MB }
foreach ($count in 1..5) {
    $plan = New-ReimportPlan $tiles $sizes 200GB $count
    $distribution = @($plan.Queues.Values | ForEach-Object { $_.Count })
    $coverage = @($plan.Queues.Values | ForEach-Object { $_ } | Sort-Object -Unique)
    Assert-Fixture ($plan.Queues.Count -eq $count -and $coverage.Count -eq 54 -and
        ($distribution | Measure-Object -Sum).Sum -eq 54 -and
        ($distribution | Measure-Object -Maximum).Maximum -eq [math]::Ceiling(54 / $count)) "podział 54 kafli na $count"
}
foreach ($case in @(@{ Free = 105GB; Count = 5 }, @{ Free = 92GB; Count = 4 }, @{ Free = 53GB; Count = 1 })) {
    $plan = New-ReimportPlan $tiles $sizes $case.Free 0
    Assert-Fixture ($plan.Queues.Count -eq $case.Count -and $plan.RequiredBytes -eq $case.Free) "auto przy $($case.Free / 1GB) GiB wybiera $($case.Count)"
}
$plan = New-ReimportPlan $tiles $sizes 104GB 5
$blocked = $false
try { Assert-ReimportSpace 104GB ($plan.RequiredBytes - $reimportDiskReserve) 'fixture przed startem' }
catch { $blocked = $_.Exception.Message -like 'Za mało miejsca*105*' }
Assert-Fixture $blocked 'jawne pięć kolejek odrzucone przy niedoborze'
$blocked = $false
try { Assert-ReimportSpace 94GB (5 * 13GB - 10GB) 'fixture przed kolejnym robotnikiem' }
catch { $blocked = $_.Exception.Message -like 'Za mało miejsca*95*' }
Assert-Fixture $blocked 'kontrola przed kolejnym robotnikiem uwzględnia zajęte miejsce'
Assert-ReimportSpace 95GB (5 * 13GB - 10GB) 'fixture na granicy'
$plan = New-ReimportPlan $tiles $sizes 52GB 0
Assert-Fixture ($plan.Queues.Count -eq 1 -and $plan.RequiredBytes -gt 52GB) 'auto zgłasza koszt minimum, gdy nawet jedna kolejka się nie mieści'

$plan = New-ReimportPlan $tiles $sizes 70GB 2
Assert-Fixture ($plan.RequiredBytes -eq 66GB) 'świeży start ma budżet 66 GiB dla dwóch kolejek'
$plan = New-ReimportPlan $tiles $sizes 50GB 0 0 {
    param($queues, $workerBytes)
    if ($queues.Count -eq 2) {
        foreach ($key in $queues.Keys) { [pscustomobject]@{ Key = $key; PresentBytes = 10GB } }
    }
}
Assert-Fixture ($plan.Queues.Count -eq 2 -and $plan.RequiredBytes -eq 46GB) 'wznowienie po błędzie przy 50 GiB zachowuje dwie kolejki i wymaga 46 GiB'
Assert-ReimportSpace 50GB ($plan.RequiredBytes - $reimportDiskReserve) 'fixture wznowienia'
$plan = New-ReimportPlan $tiles $sizes 67GB 2 2GB
Assert-Fixture ($plan.RequiredBytes -eq 68GB) 'świeży staging powiększa budżet z 66 do 68 GiB'
$blocked = $false
try { Assert-ReimportSpace 41GB (2 * 1GB) 'fixture cała publikacja' }
catch { $blocked = $_.Exception.Message -like 'Za mało miejsca*42*' }
Assert-Fixture $blocked 'przy 41 GiB dwa zapisy po 1 GiB zatrzymują całą publikację przed pierwszym kaflem'
Assert-ReimportSpace 42GB 2GB 'fixture publikacja na granicy'

$scratch = Join-Path $PSScriptRoot "fixture-$([guid]::NewGuid().ToString('N'))"
$repo = "$scratch/repo"
try {
    New-Item -ItemType Directory -Force -Path "$repo/game/ProjectSettings", "$repo/artifacts/regen-wave-18-s25", "$repo/artifacts/unused" | Out-Null
    Set-Content -LiteralPath "$repo/game/ProjectSettings/ProjectVersion.txt" -Value 'fixture'
    Set-Content -LiteralPath "$repo/artifacts/regen-wave-18-s25/shim.txt" -Value 'fixture'
    Set-Content -LiteralPath "$repo/artifacts/unused/bulk.txt" -Value 'fixture'
    git -C $repo init -q
    if ($LASTEXITCODE) { throw 'Fixture: git init' }
    git -C $repo add .
    if ($LASTEXITCODE) { throw 'Fixture: git add' }
    git -C $repo -c user.name=Fixture -c user.email=fixture@example.invalid commit -qm fixture
    if ($LASTEXITCODE) { throw 'Fixture: git commit' }
    $revision = git -C $repo rev-parse HEAD
    $seed = 'A' * 64
    $worker = Join-Path $scratch "w18-$($revision.Substring(0, 8))-A-$($seed.Substring(0, 12))"
    Initialize-ReimportCheckout $repo $worker $revision
    Initialize-ReimportCheckout $repo $worker $revision
    Assert-Fixture ((Test-Path "$worker/artifacts/regen-wave-18-s25/shim.txt") -and
        -not (Test-Path "$worker/artifacts/unused/bulk.txt") -and -not (Test-Path "$worker/game/Library")) 'sparse checkout bez cudzych artefaktów i Library'

    $source = "$repo/game/Assets/_Generated"
    $destination = "$worker/game/Assets/_Generated"
    New-Item -ItemType Directory -Force -Path "$source/World/tile-innej-kolejki", "$source/Truck" | Out-Null
    Set-Content -LiteralPath "$source/World/tile-innej-kolejki/scene.unity" -Value 'fixture'
    Set-Content -LiteralPath "$source/World.meta" -Value 'world guid'
    Set-Content -LiteralPath "$source/Truck/cab.prefab" -Value 'fixture'
    Set-Content -LiteralPath "$source.meta" -Value 'assets guid'
    Copy-WaveTree $source "$scratch/old-copy" @('/XD', "$source/World") | Out-Host
    Write-Host "Stare /XD z mieszanymi separatorami skopiowało cudzy kafel: $(Test-Path "$scratch/old-copy/World/tile-innej-kolejki/scene.unity")"
    Copy-ReimportCommonAssets $source $destination
    Assert-Fixture ((Test-Path "$destination/Truck/cab.prefab") -and (Test-Path "$destination.meta") -and
        (Test-Path "$destination/World.meta") -and -not (Test-Path "$destination/World")) 'wspólne Assets zachowują .meta i nie kopiują World'

    $input = "$repo/raw-fixture"
    New-Item -ItemType Directory -Force -Path $input, "$repo/photo-fixture" | Out-Null
    Set-Content -LiteralPath "$input/chunk_0_0.glb" -Value '0001'
    Set-Content -LiteralPath "$repo/photo-fixture/input.meta" -Value 'zachowaj'
    $rel = 'Data/raw/derived/tile-1/world'
    $beforeBytes = Get-ReimportTreeBytes $worker
    Assert-Fixture ((Get-ReimportCheckoutBytes $repo $worker $revision 13GB) -eq $beforeBytes) 'pomiar liczy zachowany checkout z właściwą rewizją'
    Assert-Fixture ((Get-ReimportCheckoutBytes $repo "$worker-inny-seed" $revision 13GB) -eq 0) 'inny seed nie daje kredytu za stary checkout'
    $blocked = $false
    try { Get-ReimportCheckoutBytes $repo $worker ('0' * 40) 13GB }
    catch { $blocked = $_.Exception.Message -like 'Nieprawidłowa rewizja*' }
    Assert-Fixture $blocked 'obca rewizja odrzucona przed pomiarem'
    Set-ReimportJunction $input "$worker/$rel"
    Set-ReimportJunction $input "$worker/$rel"
    Set-ReimportJunction "$repo/photo-fixture" "$worker/Data/photos"
    Assert-Fixture ((Get-ReimportTreeBytes $worker) -eq $beforeBytes) 'pomiar robotnika pomija bajty za junctionem'
    $hash = Get-TileImportInput $worker 'tile-1' $seed
    $date = (Get-Item "$input/chunk_0_0.glb").LastWriteTimeUtc
    Set-Content -LiteralPath "$input/chunk_0_0.glb" -Value '0002'
    (Get-Item "$input/chunk_0_0.glb").LastWriteTimeUtc = $date
    Assert-Fixture ($hash -cne (Get-TileImportInput $worker 'tile-1' $seed)) 'hash wykrywa zmianę GLB za junctionem przy tej samej dacie'

    $sceneSource = "$destination/World/tile-1"
    $sceneTarget = "$source/World/tile-1"
    New-Item -ItemType Directory -Force -Path $sceneSource | Out-Null
    Set-Content -LiteralPath "$sceneSource.meta" -Value 'tile guid'
    foreach ($file in 'World_tile-1.unity', 'World_tile-1_Tile.unity', 'World_tile-1_High.unity', 'World_tile-1_High_Tile.unity', 'Instances.asset') {
        Set-Content -LiteralPath "$sceneSource/$file" -Value 'fixture'
        Set-Content -LiteralPath "$sceneSource/$file.meta" -Value 'fixture guid'
    }
    $files = @(Get-TileOutputFiles $sceneSource)
    $outputHash = Get-TileOutput $sceneSource $files
    $copyBytes = (Get-ReimportTreeBytes $sceneSource) + (Get-Item "$sceneSource.meta").Length
    Assert-Fixture ((Get-TilePublishBytes $sceneSource $sceneTarget $outputHash $files) -eq $copyBytes) 'nowy kafel rezerwuje pełną kopię i nadrzędne .meta kafla'
    Publish-TileImport 'tile-1' $sceneSource $sceneTarget $outputHash "$scratch/quarantine"
    Assert-Fixture ((Get-TilePublishBytes $sceneSource $sceneTarget $outputHash $files) -eq 0) 'zgodny wynik podczas wznowienia nie rezerwuje kopii'
    Set-Content -LiteralPath "$sceneTarget/Instances.asset" -Value 'podmienione'
    Assert-Fixture ((Get-TilePublishBytes $sceneSource $sceneTarget $outputHash $files) -eq $copyBytes) 'różne bajty wymagają budżetu publikacji także przy nadpisaniu'
    Publish-TileImport 'tile-1' $sceneSource $sceneTarget $outputHash "$scratch/quarantine"
    Assert-Fixture ($outputHash -ceq (Get-TileOutput $sceneTarget @(Get-TileOutputFiles $sceneTarget))) 'publikacja wykrywa i naprawia podmienione bajty wyniku'

    $job = [pscustomobject]@{ Worker = $worker; Key = 'A'; Seed = $seed }
    Remove-ReimportCheckout $repo $job $revision
    Assert-Fixture (-not (Test-Path $worker) -and (Test-Path "$input/chunk_0_0.glb") -and
        (Test-Path "$repo/photo-fixture/input.meta") -and (Test-Path "$source/World.meta")) 'sprzątanie checkoutu zachowuje wejścia i ich .meta'
}
finally {
    if (Test-Path -LiteralPath $scratch) {
        $absolute = (Get-Item -LiteralPath $scratch).FullName
        $prefix = [IO.Path]::GetFullPath($PSScriptRoot) + [IO.Path]::DirectorySeparatorChar + 'fixture-'
        if (-not $absolute.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { throw "Odmowa sprzątania fixture: $absolute" }
        foreach ($link in Get-ChildItem -LiteralPath $absolute -Recurse -Force -Attributes ReparsePoint) {
            if ($link.LinkType -ne 'Junction') { throw "Nierozpoznany punkt ponownej analizy: $($link.FullName)" }
            [IO.Directory]::Delete($link.FullName, $false)
        }
        Remove-Item -LiteralPath $absolute -Recurse -Force
    }
}
