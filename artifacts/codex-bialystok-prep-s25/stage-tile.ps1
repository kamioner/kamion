#requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^[a-z0-9]+(?:-[a-z0-9]+)*$')][string]$Region,
    [Parameter(Mandatory)][string]$Root,
    [string]$Plan,
    [string]$CacheRoot = 'C:\Users\matma\Documents\Claude\kamion',
    [switch]$CheckOnly,
    [string]$ApprovedPackages,
    [string]$ApprovedSheets
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$rootPath = (Resolve-Path -LiteralPath $Root).ProviderPath
. (Join-Path $rootPath 'scripts/worktree-paths.ps1')

# Write only to a registered physical worktree, excluding the primary checkout.
$registered = @(Get-RegisteredWorktreePaths $rootPath)
if (!$CheckOnly -and ($rootPath -notin $registered -or $rootPath -eq $registered[0] -or
        $false)) {
    throw 'Podaj fizyczną ścieżkę z git worktree list do prywatnego worktree (nie główny checkout).'
}
if (!$CheckOnly) {
    for ($dir = [IO.DirectoryInfo]::new($rootPath); $dir; $dir = $dir.Parent) {
        $null = Get-PlainWorktreeDirectory $dir.FullName
    }
}
if (!$Plan) {
    $Plan = if ($Region -in 'dw676-suprasl-01','dw676-suprasl-02','dw676-suprasl-03') {
        Join-Path $rootPath 'Data/Plans/d67-etap4'
    } else {
        $cityPlan = Join-Path $PSScriptRoot 'wejscia'
        $westPlan = Join-Path $cityPlan 'nmt-2022'
        if ((Test-Path -LiteralPath (Join-Path $westPlan 'queue.csv')) -and
            (Import-Csv -LiteralPath (Join-Path $westPlan 'queue.csv') | Where-Object tile -eq $Region)) {
            $westPlan
        } else { $cityPlan }
    }
}
if (!(Test-Path -LiteralPath $Plan -PathType Container)) {
    throw "$($Region): brak zaakceptowanego planu $Plan. Przekaż katalog przez -Plan."
}
$entries = @(Import-Csv -LiteralPath (Join-Path $Plan 'queue.csv') | Where-Object tile -eq $Region)
if ($entries.Count -ne 1) { throw "$($Region): oczekiwano jednego wpisu w queue.csv." }

$cachePath = (Resolve-Path -LiteralPath $CacheRoot).ProviderPath
if (!$CheckOnly -and ($cachePath -eq $rootPath -or
        $cachePath.StartsWith($rootPath + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase))) {
    throw 'Cache źródłowy musi być poza worktree wykonawcy.'
}
$catalog = Join-Path $rootPath 'Data/SourceManifests'
function Read-Manifest([string]$Id) {
    if ($Id -notmatch '^[a-z0-9-]+$') { throw "Nieprawidłowy ID manifestu $Id" }
    Get-Content -LiteralPath (Join-Path $catalog "$Id.json") -Raw | ConvertFrom-Json
}
function Assert-ManifestId($manifest, [string]$expectedId) {
    $actualId = $null
    if ($null -ne $manifest -and $manifest.PSObject.Properties['id']) {
        $actualId = $manifest.id
    }
    if ($actualId -isnot [string] -or $actualId -cne $expectedId) {
        if ($null -eq $actualId) { $actualId = '<brak>' }
        elseif ($actualId -isnot [string]) { $actualId = ConvertTo-Json -InputObject $actualId -Compress }
        throw "$($Region): oczekiwano id=$expectedId, odczytano id=$actualId"
    }
}
function Test-Record($Record, [string]$Path) {
    (Test-Path -LiteralPath $Path -PathType Leaf) -and
        (Get-Item -LiteralPath $Path).Length -eq [long]$Record.size_bytes -and
        (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -eq $Record.sha256
}
function Test-RawPath([string]$Path) {
    $Path -cmatch '^Data/raw/(gugik|osm)/(?:[A-Za-z0-9_-][A-Za-z0-9_.-]*/)*[A-Za-z0-9_-][A-Za-z0-9_.-]*\z' -and
        $Path -notmatch '(?:^|/)(?:CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])(?:[./]|$)|\.(?:/|$)'
}

# Frozen from wejscia (including nmt-2022) and Data/Plans/d67-etap4.
# Never infer coverage from the candidate plan, even for the default -Plan.
$twoCounties = @(
    'bialystok-antoniuk','bialystok-bacieczki-dobrzyniewo','bialystok-bacieczki-lence',
    'bialystok-bacieczki-polnoc','bialystok-bagnowka','bialystok-bagnowka-sowlany',
    'bialystok-bema','bialystok-dojlidy-gorne','bialystok-dojlidy-izabelin',
    'bialystok-dojlidy-kolonia','bialystok-dojlidy-solniczki','bialystok-dojlidy-stoczni',
    'bialystok-dojlidy-zabludowska','bialystok-krywlany-olmonty','bialystok-piaski',
    'bialystok-pieczurki','bialystok-pieczurki-grabowka','bialystok-sienkiewicza',
    'bialystok-skorupy','bialystok-starosielce-klepacze','bialystok-starosielce-zachod',
    'bialystok-zawady-zachod'
)
$packagePath = Join-Path $Plan 'paczki-powiatowe.csv'
$expected = @(
    if ($Region -in $twoCounties -or $Region -match '^dw676-suprasl-0[1-5]$') {
        '2002/bdot10k','2002/lod1-2024','2002/lod2-2017'
        '2061/bdot10k','2061/lod1-2024','2061/lod2-2017'
    } elseif ($Region -match '^dw676-suprasl-0[6-8]$') {
        '2002/bdot10k','2002/lod1-2024','2002/lod2-2017'
    } elseif ($ApprovedPackages -and
              (Resolve-Path -LiteralPath $ApprovedPackages).ProviderPath -ne (Resolve-Path -LiteralPath $packagePath).ProviderPath) {
        Import-Csv -LiteralPath $ApprovedPackages | Where-Object region -eq $Region |
            ForEach-Object { "$($_.teryt)/$($_.paczka)" }
    }
)
if (!$expected.Count) { throw "$($Region): podaj niezależną listę -ApprovedPackages (region,teryt,paczka)." }
$packages = @(Import-Csv -LiteralPath $packagePath | Where-Object region -eq $Region)
$actual = @($packages | ForEach-Object { "$($_.teryt)/$($_.paczka)" })
$missing = @($expected | Where-Object { $_ -cnotin $actual })
if ($missing.Count) { throw "$($Region): brakujące pary TERYT/paczka: $($missing -join ', ')" }
if ($actual.Count -ne $expected.Count -or @($actual | Where-Object { $_ -cnotin $expected }).Count -or
    @($actual | Sort-Object -Unique).Count -ne $actual.Count -or
    @($packages | Where-Object status -ne 'LOKALNIE').Count) {
    throw "$($Region): nadmiarowe, powtórzone lub niezaakceptowane paczki powiatowe."
}
# Snapshot of wejscia, wejscia/nmt-2022 and Data/Plans/d67-etap4 at 4408c2d07.
# Keep this independent of the CSV under review, including the default plan.
$coverage = @{
    'bialystok-antoniuk' = 'NMT/N-34-107-C-a-2-2 NMT/N-34-107-C-a-2-4 NMT/N-34-107-C-b-1-1 NMT/N-34-107-C-b-1-3 ORTO/N-34-107-C-a-2-2 ORTO/N-34-107-C-a-2-4 ORTO/N-34-107-C-b-1-1 ORTO/N-34-107-C-b-1-3'
    'bialystok-bacieczki-dobrzyniewo' = 'NMT/N-34-107-A-c-3-2 NMT/N-34-107-A-c-3-4 NMT/N-34-107-A-c-4-1 NMT/N-34-107-A-c-4-3 ORTO/N-34-107-A-c-3-2 ORTO/N-34-107-A-c-3-4 ORTO/N-34-107-A-c-4-1 ORTO/N-34-107-A-c-4-3'
    'bialystok-bacieczki-lence' = 'NMT/N-34-107-A-c-4-1 NMT/N-34-107-A-c-4-2 NMT/N-34-107-A-c-4-4 ORTO/N-34-107-A-c-4-1 ORTO/N-34-107-A-c-4-2'
    'bialystok-bacieczki-polnoc' = 'NMT/N-34-107-A-c-4-1 NMT/N-34-107-A-c-4-2 NMT/N-34-107-A-c-4-3 NMT/N-34-107-A-c-4-4 ORTO/N-34-107-A-c-4-1 ORTO/N-34-107-A-c-4-2 ORTO/N-34-107-A-c-4-3 ORTO/N-34-107-A-c-4-4'
    'bialystok-bagnowka' = 'NMT/N-34-107-A-d-4-3 NMT/N-34-107-C-b-2-1 NMT/N-34-107-C-b-2-2 ORTO/N-34-107-C-b-2-1 ORTO/N-34-107-C-b-2-2'
    'bialystok-bagnowka-sowlany' = 'NMT/N-34-107-C-b-2-2 NMT/N-34-107-D-a-1-1 NMT/N-34-107-D-a-1-3 ORTO/N-34-107-C-b-2-2 ORTO/N-34-107-D-a-1-1 ORTO/N-34-107-D-a-1-3'
    'bialystok-bema' = 'NMT/N-34-107-C-a-2-4 NMT/N-34-107-C-a-4-2 NMT/N-34-107-C-b-1-3 NMT/N-34-107-C-b-3-1 ORTO/N-34-107-C-a-2-4 ORTO/N-34-107-C-a-4-2 ORTO/N-34-107-C-b-1-3 ORTO/N-34-107-C-b-3-1'
    'bialystok-dojlidy-gorne' = 'NMT/N-34-107-C-b-4-3 NMT/N-34-107-C-b-4-4 NMT/N-34-107-C-d-2-1 NMT/N-34-107-C-d-2-2 ORTO/N-34-107-C-b-4-3 ORTO/N-34-107-C-b-4-4 ORTO/N-34-107-C-d-2-1 ORTO/N-34-107-C-d-2-2'
    'bialystok-dojlidy-izabelin' = 'NMT/N-34-107-C-b-3-4 NMT/N-34-107-C-b-4-3 NMT/N-34-107-C-d-1-2 NMT/N-34-107-C-d-2-1 ORTO/N-34-107-C-b-3-4 ORTO/N-34-107-C-b-4-3 ORTO/N-34-107-C-d-1-2 ORTO/N-34-107-C-d-2-1'
    'bialystok-dojlidy-kolonia' = 'NMT/N-34-107-C-b-4-1 NMT/N-34-107-C-b-4-2 NMT/N-34-107-C-b-4-3 NMT/N-34-107-C-b-4-4 ORTO/N-34-107-C-b-4-1 ORTO/N-34-107-C-b-4-2 ORTO/N-34-107-C-b-4-3 ORTO/N-34-107-C-b-4-4'
    'bialystok-dojlidy-solniczki' = 'NMT/N-34-107-C-d-2-1 NMT/N-34-107-C-d-2-2 NMT/N-34-107-C-d-2-3 NMT/N-34-107-C-d-2-4 ORTO/N-34-107-C-d-2-1 ORTO/N-34-107-C-d-2-2 ORTO/N-34-107-C-d-2-3 ORTO/N-34-107-C-d-2-4'
    'bialystok-dojlidy-stoczni' = 'NMT/N-34-107-C-b-4-2 NMT/N-34-107-C-b-4-4 NMT/N-34-107-D-a-3-1 NMT/N-34-107-D-a-3-3 ORTO/N-34-107-C-b-4-2 ORTO/N-34-107-C-b-4-4 ORTO/N-34-107-D-a-3-1 ORTO/N-34-107-D-a-3-3'
    'bialystok-dojlidy-zabludowska' = 'NMT/N-34-107-C-b-4-4 NMT/N-34-107-C-d-2-2 NMT/N-34-107-D-a-3-3 NMT/N-34-107-D-c-1-1 ORTO/N-34-107-C-b-4-4 ORTO/N-34-107-C-d-2-2 ORTO/N-34-107-D-a-3-3 ORTO/N-34-107-D-c-1-1'
    'bialystok-krywlany-olmonty' = 'NMT/N-34-107-C-b-3-3 NMT/N-34-107-C-b-3-4 NMT/N-34-107-C-d-1-1 NMT/N-34-107-C-d-1-2 ORTO/N-34-107-C-b-3-3 ORTO/N-34-107-C-b-3-4 ORTO/N-34-107-C-d-1-1 ORTO/N-34-107-C-d-1-2'
    'bialystok-piaski' = 'NMT/N-34-107-C-b-1-3 NMT/N-34-107-C-b-1-4 NMT/N-34-107-C-b-3-1 NMT/N-34-107-C-b-3-2 ORTO/N-34-107-C-b-1-3 ORTO/N-34-107-C-b-1-4 ORTO/N-34-107-C-b-3-1 ORTO/N-34-107-C-b-3-2'
    'bialystok-pieczurki' = 'NMT/N-34-107-C-b-2-1 NMT/N-34-107-C-b-2-2 NMT/N-34-107-C-b-2-3 NMT/N-34-107-C-b-2-4 ORTO/N-34-107-C-b-2-1 ORTO/N-34-107-C-b-2-2 ORTO/N-34-107-C-b-2-3 ORTO/N-34-107-C-b-2-4'
    'bialystok-pieczurki-grabowka' = 'NMT/N-34-107-C-b-2-2 NMT/N-34-107-C-b-2-4 NMT/N-34-107-D-a-1-1 NMT/N-34-107-D-a-1-3 ORTO/N-34-107-C-b-2-2 ORTO/N-34-107-C-b-2-4 ORTO/N-34-107-D-a-1-1 ORTO/N-34-107-D-a-1-3'
    'bialystok-sienkiewicza' = 'NMT/N-34-107-C-b-1-1 NMT/N-34-107-C-b-1-2 NMT/N-34-107-C-b-1-3 NMT/N-34-107-C-b-1-4 ORTO/N-34-107-C-b-1-1 ORTO/N-34-107-C-b-1-2 ORTO/N-34-107-C-b-1-3 ORTO/N-34-107-C-b-1-4'
    'bialystok-skorupy' = 'NMT/N-34-107-C-b-2-3 NMT/N-34-107-C-b-2-4 NMT/N-34-107-C-b-4-1 NMT/N-34-107-C-b-4-2 ORTO/N-34-107-C-b-2-3 ORTO/N-34-107-C-b-2-4 ORTO/N-34-107-C-b-4-1 ORTO/N-34-107-C-b-4-2'
    'bialystok-starosielce-klepacze' = 'NMT/N-34-107-C-a-3-2 NMT/N-34-107-C-a-3-4 NMT/N-34-107-C-a-4-1 NMT/N-34-107-C-a-4-3 ORTO/N-34-107-C-a-3-2 ORTO/N-34-107-C-a-3-4 ORTO/N-34-107-C-a-4-1 ORTO/N-34-107-C-a-4-3'
    'bialystok-starosielce-zachod' = 'NMT/N-34-107-C-a-1-4 NMT/N-34-107-C-a-2-3 NMT/N-34-107-C-a-3-2 NMT/N-34-107-C-a-4-1 ORTO/N-34-107-C-a-1-4 ORTO/N-34-107-C-a-2-3 ORTO/N-34-107-C-a-3-2 ORTO/N-34-107-C-a-4-1'
    'bialystok-zawady-zachod' = 'NMT/N-34-107-A-c-4-2 NMT/N-34-107-A-c-4-4 NMT/N-34-107-A-d-3-1 NMT/N-34-107-A-d-3-3 ORTO/N-34-107-A-c-4-2 ORTO/N-34-107-A-c-4-4 ORTO/N-34-107-A-d-3-3'
    'dw676-suprasl-01' = 'NMT/N-34-107-A-d-3-4 NMT/N-34-107-A-d-4-3 NMT/N-34-107-C-b-1-2 NMT/N-34-107-C-b-2-1 ORTO/N-34-107-A-d-3-4 ORTO/N-34-107-A-d-4-3 ORTO/N-34-107-C-b-1-2 ORTO/N-34-107-C-b-2-1'
    'dw676-suprasl-02' = 'NMT/N-34-107-A-d-4-3 NMT/N-34-107-A-d-4-4 NMT/N-34-107-C-b-2-1 NMT/N-34-107-C-b-2-2 ORTO/N-34-107-A-d-4-3 ORTO/N-34-107-A-d-4-4 ORTO/N-34-107-C-b-2-1 ORTO/N-34-107-C-b-2-2'
    'dw676-suprasl-03' = 'NMT/N-34-107-A-d-4-4 NMT/N-34-107-B-c-3-3 NMT/N-34-107-C-b-2-2 NMT/N-34-107-D-a-1-1 ORTO/N-34-107-A-d-4-4 ORTO/N-34-107-B-c-3-3 ORTO/N-34-107-C-b-2-2 ORTO/N-34-107-D-a-1-1'
    'dw676-suprasl-04' = 'NMT/N-34-107-A-d-4-2 NMT/N-34-107-A-d-4-4 NMT/N-34-107-B-c-3-1 NMT/N-34-107-B-c-3-3 ORTO/N-34-107-A-d-4-2 ORTO/N-34-107-A-d-4-4 ORTO/N-34-107-B-c-3-1 ORTO/N-34-107-B-c-3-3'
    'dw676-suprasl-05' = 'NMT/N-34-107-B-c-3-1 NMT/N-34-107-B-c-3-2 NMT/N-34-107-B-c-3-3 NMT/N-34-107-B-c-3-4 ORTO/N-34-107-B-c-3-1 ORTO/N-34-107-B-c-3-2 ORTO/N-34-107-B-c-3-3 ORTO/N-34-107-B-c-3-4'
    'dw676-suprasl-06' = 'NMT/N-34-107-B-c-3-2 NMT/N-34-107-B-c-3-4 NMT/N-34-107-B-c-4-1 NMT/N-34-107-B-c-4-3 ORTO/N-34-107-B-c-3-2 ORTO/N-34-107-B-c-3-4 ORTO/N-34-107-B-c-4-1 ORTO/N-34-107-B-c-4-3'
    'dw676-suprasl-07' = 'NMT/N-34-107-B-c-1-4 NMT/N-34-107-B-c-2-3 NMT/N-34-107-B-c-3-2 NMT/N-34-107-B-c-4-1 ORTO/N-34-107-B-c-1-4 ORTO/N-34-107-B-c-2-3 ORTO/N-34-107-B-c-3-2 ORTO/N-34-107-B-c-4-1'
    'dw676-suprasl-08' = 'NMT/N-34-107-B-c-2-3 NMT/N-34-107-B-c-2-4 NMT/N-34-107-B-c-4-1 NMT/N-34-107-B-c-4-2 ORTO/N-34-107-B-c-2-3 ORTO/N-34-107-B-c-2-4 ORTO/N-34-107-B-c-4-1 ORTO/N-34-107-B-c-4-2'
}
$sheetPath = Join-Path $Plan 'arkusze.csv'
$required = @(
    if ($coverage.ContainsKey($Region)) {
        $coverage[$Region] -split ' '
    } elseif ($ApprovedSheets -and
              (Resolve-Path -LiteralPath $ApprovedSheets).ProviderPath -ne (Resolve-Path -LiteralPath $sheetPath).ProviderPath) {
        Import-Csv -LiteralPath $ApprovedSheets | Where-Object region -eq $Region |
            ForEach-Object { "$($_.produkt)/$($_.'godło_1_5000')" }
    }
)
if (!$required.Count) { throw "$($Region): podaj niezależny wykaz -ApprovedSheets (region,produkt,godło_1_5000)." }
$sheets = @(Import-Csv -LiteralPath $sheetPath | Where-Object region -eq $Region)
$declared = @($sheets | ForEach-Object { "$($_.produkt)/$($_.'godło_1_5000')" })
$missing = @($required | Where-Object { $_ -cnotin $declared })
if ($missing.Count) { throw "$($Region): brakujące pary produkt/godło: $($missing -join ', ')" }
if ($declared.Count -ne $required.Count -or
    @($declared | Sort-Object -Unique).Count -ne $declared.Count -or
    @($declared | Where-Object { $_ -cnotin $required -or $_ -cnotmatch '^(NMT|ORTO)/\S+$' }).Count) {
    throw "$($Region): nadmiarowe, powtórzone lub nieprawidłowe arkusze."
}
$pins = @(Import-Csv -LiteralPath (Join-Path $Plan 'cache.csv'))
$records = @(
    foreach ($product in 'NMT','ORTO') {
        $selection = @($sheets | Where-Object produkt -eq $product)
        if (!$selection.Count) { throw "$($Region): brak arkuszy $product." }
        foreach ($sheet in $selection) {
            $godlo = $sheet.'godło_1_5000'
            $chosen = @($pins | Where-Object { $_.godlo -eq $godlo -and $_.manifest -like "gugik-$product-*" })
            if ($sheet.status -ne 'LOKALNIE' -or $chosen.Count -ne 1) {
                throw "$($Region): $product $godlo bez jednoznacznego pinu."
            }
            $pin = $chosen[0]
            $source = Read-Manifest $pin.manifest
            if ($null -eq $source -or !$source.PSObject.Properties['product'] -or
                    $source.product -isnot [string] -or $source.product -cne $product) {
                throw "$($pin.manifest): oczekiwano product=$product."
            }
            $chosenFiles = @($source.files | Where-Object {
                $_.godlo -eq $godlo -and $_.local_path -ceq $pin.local_path -and $_.sha256 -eq $pin.sha256
            })
            if ($chosenFiles.Count -ne 1) { throw "Niezgodny pin $product $godlo w $($pin.manifest)." }
            $chosenFiles[0]
        }
    }
    foreach ($package in $packages) {
        $expectedId = "gugik-$($package.paczka)-$($package.teryt)"
        $manifest = Read-Manifest $expectedId
        Assert-ManifestId $manifest $expectedId
        $files = $manifest.files
        if (!$files) { throw "Pusta paczka $($package.paczka) $($package.teryt)." }
        $files
    }
    $authored = Join-Path $rootPath "Data/Regions/$Region/sources.authored.json"
    if (Test-Path -LiteralPath $authored -PathType Leaf) {
        $pin = (Get-Content -LiteralPath $authored -Raw | ConvertFrom-Json -AsHashtable)['pins']
        if ($pin -and $pin['nmt_fallback_manifest']) {
            $fallback = Read-Manifest $pin['nmt_fallback_manifest']
            Assert-ManifestId $fallback $pin['nmt_fallback_manifest']
            $actualRegion = $null
            if ($null -ne $fallback -and $fallback.PSObject.Properties['region']) {
                $actualRegion = $fallback.region
            }
            if ($actualRegion -isnot [string] -or $actualRegion -cne $Region) {
                if ($null -eq $actualRegion) { $actualRegion = '<brak>' }
                elseif ($actualRegion -isnot [string]) { $actualRegion = ConvertTo-Json -InputObject $actualRegion -Compress }
                throw "Manifest zapasowy NMT: oczekiwano region=$Region, odczytano region=$actualRegion"
            }
            if ($fallback.product -ne 'NMT' -or !$fallback.files) {
                throw "$($Region): nieprawidłowy manifest zapasowy NMT."
            }
            $fallback.files
        }
    }
    Read-Manifest 'osm-geofabrik-podlaskie'
)

$copies = @{}
$verifiedBySha = @{}
$cacheManifests = $null
foreach ($record in $records) {
    $rel = $record.local_path
    if (!(Test-RawPath $rel) -or $record.sha256 -notmatch '^[0-9a-f]{64}$') {
        throw "Nieprawidłowy rekord stagingu: $rel"
    }
    if (!$record.PSObject.Properties['size_bytes'] -or
            ($record.size_bytes -isnot [long] -and $record.size_bytes -isnot [int]) -or
            $record.size_bytes -le 0) {
        throw "Pole size_bytes musi być dodatnią liczbą całkowitą JSON w zakresie Int64: $rel"
    }
    if ($copies.ContainsKey($rel)) {
        if ($copies[$rel].Record.sha256 -ne $record.sha256) { throw "Dwa różne SHA dla $rel." }
        if ([long]$copies[$rel].Record.size_bytes -ne [long]$record.size_bytes) {
            throw "Dwa różne rozmiary dla $rel."
        }
        continue
    }
    $sourcePath = $verifiedBySha[$record.sha256]
    if (!$sourcePath) {
        $sourcePath = Join-Path $cachePath $rel
        if (!(Test-Record $record $sourcePath)) {
            if ($null -eq $cacheManifests) {
                $cacheManifests = @(Get-ChildItem -LiteralPath (Join-Path $cachePath 'Data/SourceManifests') -Filter 'gugik-*.json' -File)
            }
            # Alternate cache entries must match the selected bytes by SHA.
            $sourcePath = $null
            foreach ($manifest in ($cacheManifests | Select-String -SimpleMatch $record.sha256 -List)) {
                $cached = Get-Content -LiteralPath $manifest.Path -Raw | ConvertFrom-Json -AsHashtable
                foreach ($entry in $cached['files']) {
                    if ($entry.sha256 -ne $record.sha256 -or !(Test-RawPath $entry.local_path)) { continue }
                    $candidate = Join-Path $cachePath $entry.local_path
                    if (Test-Record $record $candidate) { $sourcePath = $candidate; break }
                }
                if ($sourcePath) { break }
            }
        }
        if (!$sourcePath) { throw "Brak zweryfikowanego pliku $rel (SHA $($record.sha256))." }
        $verifiedBySha[$record.sha256] = $sourcePath
    } elseif ((Get-Item -LiteralPath $sourcePath).Length -ne [long]$record.size_bytes) {
        throw "Niezgodny rozmiar przypięty dla $rel."
    }
    $copies[$rel] = @{ Record = $record; Source = $sourcePath }
}

$bytes = [long](($copies.Values | ForEach-Object { [long]$_.Record.size_bytes } | Measure-Object -Sum).Sum)
if (!$CheckOnly) {
    $data = Join-Path $rootPath 'Data'
    $raw = Join-Path $data 'raw'
    $null = Get-PlainWorktreeDirectory $data
    $null = Get-PlainWorktreeDirectory $raw
    foreach ($name in 'derived','gugik','osm') {
        $dir = Join-Path $raw $name
        $existing = Get-Item -LiteralPath $dir -Force -ErrorAction SilentlyContinue
        if ($existing -and $existing.LinkType -eq 'Junction') {
            # Non-recursive Windows delete unlinks only the junction.
            [IO.Directory]::Delete($dir)
        } else {
            $null = Get-PlainWorktreeDirectory $dir
        }
        [IO.Directory]::CreateDirectory($dir) | Out-Null
    }
    $tileDir = Join-Path $raw "derived/$Region"
    $null = Get-PlainWorktreeDirectory $tileDir
    [IO.Directory]::CreateDirectory($tileDir) | Out-Null

    foreach ($rel in ($copies.Keys | Sort-Object)) {
        $entry = $copies[$rel]
        $parent = $raw
        $parts = $rel.Split('/')
        foreach ($part in $parts[2..($parts.Length - 2)]) {
            $parent = Join-Path $parent $part
            $null = Get-PlainWorktreeDirectory $parent
            [IO.Directory]::CreateDirectory($parent) | Out-Null
        }
        $dest = Join-Path $parent $parts[-1]
        $existing = Get-Item -LiteralPath $dest -Force -ErrorAction SilentlyContinue
        if ($existing) {
            if (!$existing.PSIsContainer -and !$existing.LinkType -and
                !($existing.Attributes -band [IO.FileAttributes]::ReparsePoint) -and (Test-Record $entry.Record $dest)) { continue }
            throw "Konflikt z istniejącym plikiem stagingu: $dest"
        }
        $tmp = Join-Path $parent ('.stage-' + [guid]::NewGuid().ToString('N'))
        try {
            [IO.File]::Copy($entry.Source, $tmp)
            if (!(Test-Record $entry.Record $tmp)) { throw "Kopia nie zgadza się z manifestem: $dest" }
            [IO.File]::Move($tmp, $dest)
        } finally {
            if ([IO.File]::Exists($tmp)) { [IO.File]::Delete($tmp) }
        }
    }
}
[pscustomobject]@{ Region = $Region; Files = $copies.Count; Bytes = $bytes; CheckOnly = [bool]$CheckOnly; Plan = $Plan }
