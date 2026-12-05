# Pakuje do ZIP wszystko z Kamiona, czego nie ma w gicie, na przenosiny na nowy komputer (s23, 17.11.2026).
# Użycie: pwsh scripts/pack-migration.ps1 [-Out C:\KAMION-PRZENOSINY] [-SkipDerived] [-SkipGugik]
# Wynik: <Out>\kamion-*.zip (bez kompresji — PNG/GLB i tak są skompresowane) + MANIFEST.txt z rozmiarami i SHA-256.
# Junctiony w worktree NIE są pakowane (pakujemy tylko main: Data\raw\*).
param(
    [string]$Out = 'C:\KAMION-PRZENOSINY',
    [switch]$SkipDerived,
    [switch]$SkipGugik
)
$ErrorActionPreference = 'Stop'
$Repo = (Resolve-Path "$PSScriptRoot/..").Path
$raw = Join-Path $Repo 'Data\raw'
$refs = Join-Path $raw 'refs'
$smallPackage = 'A-dane-male'

# Zachowaj poprzednią paczkę wraz z manifestem, gdy źródło zdjęć jest niedostępne.
if (-not (Test-Path -LiteralPath $refs -PathType Container)) {
    throw "Brak wymaganego katalogu: paczka '$smallPackage', źródło '$refs'."
}

$Out = (New-Item -ItemType Directory -Path $Out -Force).FullName
Add-Type -AssemblyName System.IO.Compression.FileSystem
$log = Join-Path $Out 'MANIFEST.txt'
"Kamion — paczki przenosin, $(Get-Date -Format s), repo $Repo, main $(git -C $Repo rev-parse --short HEAD)" | Set-Content $log

function Pack([string]$name, [string[]]$sources, [string]$requiredSource) {
    # Robocopy używa kodów 1–7 również przy udanym kopiowaniu.
    $PSNativeCommandUseErrorActionPreference = $false
    $zip = Join-Path $Out "kamion-$name.zip"
    $id = [guid]::NewGuid()
    $tempRoot = [IO.Path]::TrimEndingDirectorySeparator((Resolve-Path -LiteralPath $env:TEMP).Path)
    $stage = Join-Path $tempRoot "kamion-pack-$id"
    $pendingZip = Join-Path $Out "kamion-$name.$id.tmp"
    New-Item -ItemType Directory -Path $stage | Out-Null
    try {
        foreach ($s in $sources) {
            $src, $rel = $s.Split('|')
            # Jeśli wymagany katalog zniknie po walidacji, błąd zgłosi Robocopy.
            if ($src -ne $requiredSource -and -not (Test-Path -LiteralPath $src)) {
                "  BRAK: $s" | Add-Content -LiteralPath $log
                continue
            }
            $dst = Join-Path $stage $rel
            # /XJ pomija junctiony. Kopia nadaje wpisom ZIP ścieżki względne od korzenia.
            robocopy.exe $src $dst /E /XJ /NFL /NDL /NJH /NJS /R:1 /W:1 | Out-Null
            $copyCode = $LASTEXITCODE
            if ($copyCode -ge 8) {
                throw "Robocopy (kod $copyCode), paczka '$name', źródło '$src'."
            }
        }

        [IO.Compression.ZipFile]::CreateFromDirectory($stage, $pendingZip, [IO.Compression.CompressionLevel]::NoCompression, $false)
        $h = (Get-FileHash -LiteralPath $pendingZip -Algorithm SHA256).Hash
        $size = (Get-Item -LiteralPath $pendingZip).Length / 1GB
        [IO.File]::Move($pendingZip, $zip, $true)
        "{0}  {1:N2} GB  {2}" -f (Split-Path $zip -Leaf), $size, $h | Add-Content -LiteralPath $log
        Write-Host "OK $zip"
    } finally {
        [IO.File]::Delete($pendingZip)
        $resolvedStage = (Resolve-Path -LiteralPath $stage).Path
        if ($resolvedStage -ne $stage -or (Split-Path -Parent $resolvedStage) -ne $tempRoot) {
            throw "Katalog pakowania poza katalogiem tymczasowym: $resolvedStage"
        }
        Remove-Item -LiteralPath $resolvedStage -Recurse -Force
    }
}

$mem = 'C:\Users\matma\.claude\projects\C--Users-matma-Documents-Claude-kamion\memory'

# 1) Małe i niezastąpione: zdjęcia właściciela, produkty Fab, Mapillary, OSM, CC0 + pamięć sesji + pliki lokalne repo
Pack $smallPackage @(
    "$refs|Data\raw\refs",
    "$raw\fab|Data\raw\fab",
    "$raw\mapillary|Data\raw\mapillary",
    "$raw\osm|Data\raw\osm",
    "$raw\cc0|Data\raw\cc0",
    "$mem|_pamiec-claude\memory"
) -requiredSource $refs
# 2) GUGiK (ortofoto, NMT, BDOT) — da się pobrać ponownie, ale to wiele godzin
if (-not $SkipGugik) { Pack 'B-gugik' @("$raw\gugik|Data\raw\gugik") }
# 3) Zbudowany świat (GLB kafli) — da się odbudować generatorem (~kilkanaście godzin), więc pakujemy
if (-not $SkipDerived) { Pack 'C-derived' @("$raw\derived|Data\raw\derived") }
# 4) Ostatni exe — najnowszy build z main\artifacts\win i z worktree buildowych
$exe = @(Get-ChildItem "$Repo\artifacts\win", "$Repo\.claude\worktrees\win-build*\artifacts\win" -Directory -EA SilentlyContinue | Where-Object Name -like 'kamion-*') | Sort-Object { (Get-Item (Join-Path $_.FullName 'build.json') -EA SilentlyContinue).LastWriteTime } -Descending | Select-Object -First 1
if ($exe) { Pack 'D-ostatni-exe' @("$($exe.FullName)|artifacts\win\$($exe.Name)") }
# 5) Dowody agentów z gałęzi w toku (rendery, logi) — artifacts\ każdego worktree, bez Library
$e = @()
foreach ($w in Get-ChildItem "$Repo\.claude\worktrees" -Directory -EA SilentlyContinue) {
    if (Test-Path "$($w.FullName)\artifacts") { $e += "$($w.FullName)\artifacts|worktrees\$($w.Name)\artifacts" }
    if (Test-Path "$($w.FullName)\STATUS.md") { $e += "$($w.FullName)|worktrees\$($w.Name)\_status-only" }
}
if ($e) { Pack 'E-artefakty-agentow' ($e | Where-Object { $_ -notlike '*_status-only' }) }

Copy-Item "$Repo\docs\owner\NOWY-PC-KAMION.md" $Out -Force
"GOTOWE $(Get-Date -Format s)" | Add-Content $log
Get-Content $log
