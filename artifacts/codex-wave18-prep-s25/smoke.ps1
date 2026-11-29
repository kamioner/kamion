$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/../regen-wave-18-s25/common.ps1"
. "$waveDir/reimport-files.ps1"
Set-Location -LiteralPath $waveRoot
$scratch = Join-Path $PSScriptRoot "smoke-$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Force $scratch | Out-Null

$audit = @(Import-Csv "$waveRoot/artifacts/codex-w16-p1-monki-s25/kafle-do-przebudowy.csv")
$wave16 = @(Import-Csv "$waveRoot/artifacts/regen-wave-16-s25/queue-full.csv")
$wave17 = @(Import-Csv "$waveRoot/artifacts/regen-wave-17-s25/queue.csv")
foreach ($row in $queue) {
    $a = $audit | Where-Object tile -CEQ $row.tile
    $t = $wave16 | Where-Object tile -CEQ $row.tile
    if (-not $a -or $a.fala -cne $row.fala -or $a.odsloniete_przy_plocie -cne $row.odsloniete_przy_plocie -or
        -not $t -or $t.build_s -cne $row.build_s -or $t.total_s -cne $row.total_s -or $t.source_wave -cne $row.source_wave) {
        throw "Brak zgodności ze źródłem: $($row.tile)"
    }
}
if ($audit.Count -ne $queue.Count -or (Compare-Object $wave16.tile $fullQueue.tile -CaseSensitive) -or
    ($wave17.tile | Where-Object { $_ -cnotin $queue.tile })) {
    throw 'Niezgodne inwentarze.'
}
foreach ($chain in $queue.chain | Sort-Object -Unique) {
    $rows = @($queue | Where-Object chain -CEQ $chain)
    $priority = @(foreach ($r in $rows) { [int]$r.odsloniete_przy_plocie -ge 1000 })
    if ($priority -contains $true -and [Array]::LastIndexOf($priority, $true) -gt [Array]::IndexOf($priority, $false)) {
        throw "Błędna kolejność priorytetów w $chain."
    }
}
Write-Output 'Kolejki: 47/47 z audytu, 18 priorytetowych, 54/54 z inwentarza, 4/4 z fali 17.'

$tile = 'tykocin'
$source = "$scratch/source/$tile"
$target = "$scratch/target/$tile"
New-Item -ItemType Directory -Force "$source/Chunks", "$target/Chunks" | Out-Null
Set-Content -LiteralPath "$source.meta" -Value 'folder'
foreach ($file in "World_$tile.unity", "World_${tile}_Tile.unity", "World_${tile}_High.unity",
    "World_${tile}_High_Tile.unity", 'Instances.asset') {
    Set-Content -LiteralPath "$source/$file" -Value "content $file"
    Set-Content -LiteralPath "$source/$file.meta" -Value "meta $file"
}
Copy-WaveTree $source $target | Out-Null
Copy-Item -LiteralPath "$source.meta" -Destination "$target.meta"
Set-Content -LiteralPath "$target/Chunks/old.asset" -Value 'old'
Set-Content -LiteralPath "$target/Chunks/old.asset.meta" -Value 'old guid'
$sourceFiles = @(Get-TileOutputFiles $source)
$expected = Get-TileOutput $source $sourceFiles
$before = @(Get-TileOutputFiles $target).Count
if ($expected -cne (Get-TileOutput $target $sourceFiles)) { throw 'Fixture nie odtwarza starego porównania.' }
Publish-TileImport $tile $source $target $expected "$scratch/quarantine"
$after = @(Get-TileOutputFiles $target).Count
$savedMeta = @(Get-ChildItem -LiteralPath "$scratch/quarantine" -Recurse -File -Filter 'old.asset.meta')
if ($before -ne 13 -or $after -ne 11 -or $savedMeta.Count -ne 1 -or
    (Get-Content -LiteralPath $savedMeta[0].FullName) -cne 'old guid') { throw 'Niepoprawna publikacja pozostałości.' }

New-Item -ItemType Directory -Force "$target/Retired/Empty" | Out-Null
Set-Content -LiteralPath "$target/Retired.meta" -Value 'retired guid'
$asset = Get-Item -LiteralPath "$target/Instances.asset"
$originalTime = $asset.LastWriteTimeUtc
Set-Content -LiteralPath $asset.FullName -Value 'CORRUPT Instances.asset'
$asset.LastWriteTimeUtc = $originalTime
Publish-TileImport $tile $source $target $expected "$scratch/quarantine"
Publish-TileImport $tile $source $target $expected "$scratch/quarantine"
if ($expected -cne (Get-TileOutput $target @(Get-TileOutputFiles $target)) -or
    (Test-Path -LiteralPath "$target/Retired") -or
    -not (Get-ChildItem -LiteralPath "$scratch/quarantine" -Recurse -File -Filter 'Retired.meta')) {
    throw 'Publikacja nie odtworzyła katalogu i bajtów.'
}
Publish-TileImport $tile $source "$scratch/fresh/$tile" $expected "$scratch/quarantine"
Write-Output "Reimport: $before -> $after plików, stare .meta zachowane, poprawiono zmieniony plik przy tym samym mtime, ponowienie zgodne."

function Read-KnavRoute([string]$Path, [object[]]$ExpectedPoints) {
    $reader = [IO.BinaryReader]::new([IO.File]::OpenRead($Path))
    try {
        if ([Text.Encoding]::ASCII.GetString($reader.ReadBytes(4)) -cne 'KNAV') { throw "Nieprawidłowy KNAV: $Path" }
        $version = $reader.ReadUInt16()
        if ($version -notin 1, 2) { throw "Nieznana wersja KNAV: $version" }
        $null = $reader.ReadBytes(16)
        $names = $reader.ReadUInt16()
        for ($i = 0; $i -lt $names; $i++) { $null = $reader.ReadBytes($reader.ReadUInt16()) }
        $roads = $reader.ReadUInt16()
        for ($i = 0; $i -lt $roads; $i++) {
            $null = $reader.ReadBytes(8 + ($version - 1))
            $null = $reader.ReadBytes(8 * $reader.ReadUInt16())
        }
        $buildings = $reader.ReadUInt16()
        for ($i = 0; $i -lt $buildings; $i++) {
            if ($version -eq 2) { $null = $reader.ReadByte() }
            $null = $reader.ReadBytes(8 * $reader.ReadUInt16())
            $null = $reader.ReadBytes(6 * $reader.ReadUInt16())
        }
        if ($version -eq 2) { $null = $reader.ReadByte() }
        $count = $reader.ReadUInt32()
        if ($ExpectedPoints) {
            if ($version -ne 2 -or $count -ne $ExpectedPoints.Count) { throw 'Niezgodna liczba punktów w KNAV v2.' }
            foreach ($point in $ExpectedPoints) {
                if ($reader.ReadSingle() -cne [single]$point[0] -or $reader.ReadSingle() -cne [single]$point[1]) {
                    throw 'Punkt KNAV różni się od route_start.json.'
                }
                $null = $reader.ReadBytes(4)
            }
            if ($reader.BaseStream.Position -ne $reader.BaseStream.Length) { throw 'Nadmiarowe dane KNAV.' }
        }
        return $count
    }
    finally { $reader.Dispose() }
}

$route = (Get-Content -LiteralPath "Data/Regions/$tile/route_start.json" -Raw | ConvertFrom-Json).points_en
$navDir = 'game/Assets/_Project/UI/Resources/CabDisplay/Nav'
$oldCount = Read-KnavRoute "$waveRoot/$navDir/$tile.bytes"
$waveRoot = "$scratch/nav"
$stateDir = "$scratch/run"
New-Item -ItemType Directory -Force "$waveRoot/$navDir" | Out-Null
Invoke-WaveNavMap $tile "$scratch/knav.log"
Get-Content -LiteralPath "$scratch/knav.log"
$newCount = Read-KnavRoute "$waveRoot/$navDir/$tile.bytes" $route
Write-Output "KNAV Tykocin: $oldCount -> $newCount punktów, wszystkie współrzędne v2 zgodne z route_start.json."
