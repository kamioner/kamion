# Minimalne operacje na plikach współdzielone przez koordynator i importery.
function Copy-WaveTree([string]$Source, [string]$Destination, [string[]]$Options = @()) {
    & robocopy $Source $Destination /E /R:2 /W:2 /XJ /NFL /NDL /NJH /NJS /NP @Options
    if ($LASTEXITCODE -ge 8) { throw "robocopy $Source -> $Destination (exit=$LASTEXITCODE)" }
}

function Assert-UnityClosed([string]$Project) {
    $lockFile = "$Project/Temp/UnityLockfile"
    if (Test-Path -LiteralPath $lockFile) {
        try { [IO.File]::Open($lockFile, 'Open', 'Read', 'None').Dispose() }
        catch [IO.IOException] { throw "Projekt Unity jest otwarty: $Project" }
    }
}

function Assert-TileScenes([string]$Tile, [string]$Directory) {
    $name = if ($Tile -ceq 'bialystok-industrial-c') { 'WorldC' } else { "World_$Tile" }
    foreach ($file in "${name}.unity", "${name}_Tile.unity", "${name}_High.unity", "${name}_High_Tile.unity", 'Instances.asset') {
        foreach ($path in "$Directory/$file", "$Directory/$file.meta") {
            if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Brak wyniku importu: $path" }
        }
    }
}
