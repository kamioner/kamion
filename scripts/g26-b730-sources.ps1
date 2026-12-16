#requires -Version 7.0
# RepoRoot ma układ repozytorium. RequiredIds to pełna lista dla kafla
# (w tym dodatkowe powiaty i zapasowy NMT), rozdzielona przecinkami dla -File.
param([string]$RepoRoot, [string[]]$RequiredIds)
$ErrorActionPreference = 'Stop'
$failures = 0
$checked = 0

function Write-Problem([string]$Id, [string]$Reason) {
    $script:failures++
    Write-Output "ID=$Id przyczyna=$Reason"
}

function Get-SourcePath([string]$Relative) {
    # Junction wewnątrz katalogu jest dozwolony zgodnie z D106.
    if ([string]::IsNullOrWhiteSpace($Relative) -or
        [IO.Path]::IsPathRooted($Relative) -or $Relative -match ':|(^|[\\/])\.\.([\\/]|$)') {
        throw 'nieprawidłowa ścieżka względna'
    }
    return [IO.Path]::GetFullPath($Relative, $root)
}

if ([string]::IsNullOrWhiteSpace($RepoRoot)) {
    Write-Problem 'RepoRoot' 'wymagany jawny katalog'
} else {
    try { $root = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($RepoRoot) }
    catch { Write-Problem 'RepoRoot' $_.Exception.Message }
}

$ids = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach ($item in ($RequiredIds -split ',')) {
    $id = $item.Trim()
    if ($id -cnotmatch '^(osm|gugik)-[a-zA-Z0-9_][a-zA-Z0-9_.-]*$') {
        Write-Problem "[$id]" 'nieprawidłowy identyfikator'
        continue
    }
    [void]$ids.Add($id)
}
foreach ($family in 'osm','gugik') {
    if (!($ids -clike "$family-*")) { Write-Problem $family 'brak rodziny na liście wymaganych ID' }
}

foreach ($id in $ids) {
    if (!$root) { break }
    try {
        $manifest = Get-SourcePath "Data/SourceManifests/$id.json"
        $data = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText($manifest)) -AsHashtable -NoEnumerate
        if ($data -isnot [Collections.IDictionary] -or $data['id'] -isnot [string] -or $data['id'] -cne $id) {
            throw 'niezgodne lub puste id'
        }
        $entries = $data['files']
        # Pojedynczy plik OSM ma local_path bezpośrednio w manifeście.
        if ($id -like 'osm-*' -and !$data.Contains('files')) { $entries = @($data) }
        if ($entries -isnot [array] -or !$entries.Count) { throw 'brak niepustej tablicy files' }
    } catch {
        Write-Problem $id "manifest niedostępny lub błędny ($($_.Exception.Message))"
        continue
    }

    $index = 0
    foreach ($entry in $entries) {
        $index++
        try {
            if ($entry -isnot [Collections.IDictionary] -or $entry['local_path'] -isnot [string]) {
                throw 'brak tekstowego local_path'
            }
            $path = Get-SourcePath $entry['local_path']
            $stream = [IO.File]::OpenRead($path)
            try {
                if (!$stream.Length) { throw "pusty plik $path" }
                if ($stream.ReadByte() -lt 0) { throw "brak danych $path" }
                $checked++
            } finally { $stream.Dispose() }
        } catch {
            Write-Problem $id "wpis $index niedostępny lub błędny ($($_.Exception.Message))"
        }
    }
}
Write-Output "odczytane=$checked braki=$failures"
if ($failures) { exit 1 }
exit 0
