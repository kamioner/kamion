#requires -Version 7.0
$ErrorActionPreference = 'Stop'
$repo = (Get-Item "$PSScriptRoot/../..").FullName
$scriptPath = Join-Path $repo 'scripts/g26-b730-sources.ps1'
$run = Join-Path $repo "artifacts/g26-zrodla-s25/WORKING_VALUE-$([guid]::NewGuid())"
$osm = 'osm-test'
$geo = 'gugik-nmt-test'
$both = "$osm,$geo"

function Get-Snapshot {
    Get-ChildItem -LiteralPath $root -Force -Recurse | Sort-Object FullName | ForEach-Object {
        $hash = if ($_.PSIsContainer) { 'DIR' } else { (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash }
        "$hash $([IO.Path]::GetRelativePath($root, $_.FullName))"
    }
}

function Test-Case($Name, $Expected, $Reason, $Ids = $both) {
    $root = Join-Path $run $Name
    $dir = New-Item -ItemType Directory -Path "$root/Data/SourceManifests"
    $a = @{local_path='a.bin'}
    $b = @{local_path='b.bin'}
    $pbf = @{local_path='sample.pbf'}
    $map = @{id=$osm; local_path=$pbf.local_path}
    $sheets = @{id=$geo; files=@($a,$b)}
    switch ($Name) {
        'array' { $map = @{id=$osm; files=@($pbf)} }
        'empty-list' { $sheets.files = @() }
        'bad-entry' { $b.Clear() }
        'escape' { $b.local_path = '../outside' }
        'mismatch' { $sheets.id = 'gugik-other' }
    }
    if ($Name -ne 'no-manifest') {
        $map | ConvertTo-Json | Set-Content "$dir/$osm.json"
    }
    $sheets | ConvertTo-Json | Set-Content "$dir/$geo.json"
    if ($Name -eq 'invalid-json') { Set-Content "$dir/$geo.json" '{' }
    if ($Name -notin 'no-osm','two') { Set-Content "$root/sample.pbf" WORKING_VALUE }
    Set-Content "$root/a.bin" WORKING_VALUE
    if ($Name -notin 'no-sheet','two') { Set-Content "$root/b.bin" WORKING_VALUE }
    if ($Name -eq 'empty') { [IO.File]::WriteAllBytes("$root/b.bin", @()) }

    $before = Get-Snapshot
    $before | Set-Content "$run/$Name.before"
    $lock = $null
    try {
        if ($Name -eq 'locked') { $lock = [IO.File]::Open("$root/b.bin", 'Open','Read','None') }
        [string[]]$stdout = & pwsh -NoProfile -File $scriptPath -RepoRoot $root -RequiredIds $Ids
        $code = $LASTEXITCODE
    } finally { if ($lock) { $lock.Dispose() } }
    $after = Get-Snapshot
    $after | Set-Content "$run/$Name.after"
    "[$Name] exit=$code"
    $stdout
    if (Compare-Object $before $after -CaseSensitive) { throw "$Name zmiana drzewa lub SHA256" }
    if ($code -ne [int]($Expected -gt 0) -or $stdout[-1] -notmatch " braki=$Expected$" -or
        !($stdout -match $Reason) -or ($stdout -match 'usunięt')) { throw "$Name błędny wynik" }
    "$Name drzewo i SHA256 zgodne"
}

"Fikstury WORKING_VALUE $run"
Test-Case complete 0 'odczytane=3 '
Test-Case array 0 'odczytane=3 '
Test-Case no-osm 1 'ID=osm-test .*sample.pbf'
Test-Case no-sheet 1 'ID=gugik-nmt-test .*b.bin'
Test-Case empty 1 'ID=gugik-nmt-test .*pusty plik'
Test-Case locked 1 'ID=gugik-nmt-test .*niedostępny.*b.bin'
Test-Case two 2 'ID=gugik-nmt-test .*b.bin'
Test-Case no-manifest 1 'ID=osm-test .*manifest'
Test-Case invalid-json 1 'ID=gugik-nmt-test .*manifest'
Test-Case mismatch 1 'niezgodne'
Test-Case empty-list 1 'tablicy files'
Test-Case bad-entry 1 'local_path'
Test-Case escape 1 'ścieżka względna'
Test-Case only-osm 1 'ID=gugik .*brak rodziny' $osm
Test-Case only-geo 1 'ID=osm .*brak rodziny' $geo
'PASS'
