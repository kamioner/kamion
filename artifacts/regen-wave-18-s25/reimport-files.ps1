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
    if (-not (Test-Path -LiteralPath "$Directory.meta" -PathType Leaf)) {
        throw "Brak wyniku importu: $Directory.meta"
    }
    foreach ($file in "${name}.unity", "${name}_Tile.unity", "${name}_High.unity", "${name}_High_Tile.unity", 'Instances.asset') {
        foreach ($path in "$Directory/$file", "$Directory/$file.meta") {
            if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Brak wyniku importu: $path" }
        }
    }
}

# Include relative paths, absences and bytes. The input roots world/signs may be
# junctions, so open those roots explicitly and avoid following nested junctions.
function Get-WaveFiles([string]$Directory) {
    Get-ChildItem -LiteralPath $Directory -File -Recurse -Force -ErrorAction Stop
}

function Get-WaveFingerprint([string]$Root, [string[]]$Paths, [string[]]$Exclude = @()) {
    $rootPath = [IO.Path]::GetFullPath($Root, (Get-Location).Path)
    $manifest = foreach ($path in ($Paths | Sort-Object -CaseSensitive -Unique)) {
        $item = Get-Item -LiteralPath (Join-Path $rootPath $path) -Force -ErrorAction SilentlyContinue
        if (-not $item) { "missing $path"; continue }
        $files = if ($item.PSIsContainer) { Get-WaveFiles $item.FullName } else { $item }
        foreach ($file in ($files | Sort-Object FullName -CaseSensitive)) {
            if ($Exclude.Where({ $file.Name -like $_ }, 'First').Count) { continue }
            $relative = [IO.Path]::GetRelativePath($rootPath, $file.FullName)
            "$( (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash) $relative"
        }
    }
    $bytes = [Text.Encoding]::UTF8.GetBytes($manifest -join "`n")
    [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))
}

function Read-WaveStamp([string]$Path) {
    try { Get-Content -LiteralPath $Path -Raw -ErrorAction Stop | ConvertFrom-Json -ErrorAction Stop }
    catch { } # Legacy markers and interrupted writes require verification again.
}

function Write-WaveStamp([string]$Path, [hashtable]$Value) {
    $Value | ConvertTo-Json -Compress | Set-Content -LiteralPath "$Path.tmp"
    [IO.File]::Move("$Path.tmp", $Path, $true)
}

function Get-TileImportInput([string]$Worker, [string]$Tile, [string]$Seed) {
    $tileRoot = "Data/raw/derived/$Tile"
    $paths = @("Data/Regions/$Tile", "$tileRoot/world", "$tileRoot/signs", "$tileRoot/textures", "$tileRoot/props")
    "$Seed/$(Get-WaveFingerprint $Worker $paths)"
}

function Get-WorkerLibraryFingerprint([string]$Worker) {
    Get-WaveFingerprint $Worker @('art-source/world/props', 'art-source/world/signs')
}

function Get-TileOutput([string]$Directory, [string[]]$Files) {
    Get-WaveFingerprint (Split-Path -Parent $Directory) $Files
}

function Get-TileOutputFiles([string]$Directory) {
    $directoryPath = [IO.Path]::GetFullPath($Directory, (Get-Location).Path)
    $parent = Split-Path -Parent $directoryPath
    "$(Split-Path -Leaf $directoryPath).meta"
    Get-WaveFiles $directoryPath | ForEach-Object { [IO.Path]::GetRelativePath($parent, $_.FullName) }
}

function Test-TileImport($Stamp, [string]$InputHash, [string]$Directory, [string[]]$Files) {
    $Stamp -and $Stamp.input -ceq $InputHash -and $Stamp.output -ceq (Get-TileOutput $Directory $Files)
}

function Get-TilePublishBytes([string]$Source, [string]$Target, [string]$OutputHash, [string[]]$Files) {
    if ((Test-Path -LiteralPath $Target -PathType Container) -and
        $OutputHash -ceq (Get-TileOutput $Target @(Get-TileOutputFiles $Target))) {
        return 0L
    }
    # Budget the whole copy. Don't count on space from overwritten files or
    # extras moved to quarantine on the same volume.
    $parent = Split-Path -Parent $Source
    [long]($Files | ForEach-Object {
        (Get-Item -LiteralPath (Join-Path $parent $_) -Force -ErrorAction Stop).Length
    } | Measure-Object -Sum).Sum
}

function Publish-TileImport([string]$Tile, [string]$Source, [string]$Target, [string]$OutputHash, [string]$Quarantine) {
    $exists = Test-Path -LiteralPath $Target -PathType Container
    $targetPath = [IO.Path]::GetFullPath($Target, (Get-Location).Path)
    $sourcePath = [IO.Path]::GetFullPath($Source, (Get-Location).Path)
    $targetFiles = @(if ($exists) { Get-TileOutputFiles $targetPath })
    if ($exists) {
        # Przenieś pozostałości poza Assets, razem z ich .meta. Najpierw całe
        # zbędne podkatalogi, potem pojedyncze pliki w zachowanych podkatalogach.
        $extraDirs = @(Get-ChildItem -LiteralPath $targetPath -Directory -Recurse -Force |
            Sort-Object { $_.FullName.Length } |
            Where-Object {
                $relative = [IO.Path]::GetRelativePath($targetPath, $_.FullName)
                -not (Test-Path -LiteralPath (Join-Path $sourcePath $relative) -PathType Container)
            })
        $sourceFiles = [Collections.Generic.HashSet[string]]::new([string[]]@(Get-TileOutputFiles $sourcePath), [StringComparer]::Ordinal)
        $extras = @($extraDirs | ForEach-Object FullName)
        $extras += @($targetFiles | Where-Object { -not $sourceFiles.Contains($_) } |
            ForEach-Object { Join-Path (Split-Path -Parent $targetPath) $_ })
        if ($extras.Count) {
            $saved = Join-Path $Quarantine "$Tile-$([guid]::NewGuid().ToString('N'))"
            Write-Host "Zachowuję pozostałości importu $Tile w $saved"
            $tilePrefix = $targetPath + [IO.Path]::DirectorySeparatorChar
            foreach ($path in $extras) {
                $absolute = [IO.Path]::GetFullPath($path)
                if (-not $absolute.StartsWith($tilePrefix, [StringComparison]::OrdinalIgnoreCase)) {
                    throw "Ścieżka poza katalogiem docelowym kafla: $absolute"
                }
                if (-not (Test-Path -LiteralPath $absolute)) { continue }
                $relative = [IO.Path]::GetRelativePath($targetPath, $absolute)
                $backup = Join-Path $saved $relative
                New-Item -ItemType Directory -Force (Split-Path -Parent $backup) | Out-Null
                Move-Item -LiteralPath $absolute -Destination $backup
            }
        }
    }
    if (-not $exists -or $OutputHash -cne (Get-TileOutput $Target @(Get-TileOutputFiles $Target))) {
        Copy-WaveTree $Source $Target @('/IS', '/IT', '/IM') | Out-Host
        Copy-Item -LiteralPath "$Source.meta" -Destination "$Target.meta" -Force
    }
    if ($OutputHash -cne (Get-TileOutput $Target @(Get-TileOutputFiles $Target))) {
        throw "Zestaw ścieżek lub bajty opublikowanego kafla $Tile różnią się od importu."
    }
    Assert-TileScenes $Tile $Target
}
