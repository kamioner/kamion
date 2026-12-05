param([switch]$Baseline)

$ErrorActionPreference = 'Stop'
$runtime = "$PSScriptRoot/../../artifacts/lead-s25/redo-runner/runtime.ps1"
if ($Baseline) {
    $base = 'fa5b0d93d37f640bbc4fb89fed84a6520aff68ab'
    $oldRuntime = git -C "$PSScriptRoot/../.." show "${base}:artifacts/lead-s25/redo-runner/runtime.ps1"
    if ($LASTEXITCODE) { throw "Nie znaleziono źródłowej wersji runnera: $base" }
    . ([scriptblock]::Create($oldRuntime -join "`n"))
} else {
    . $runtime
}

# Override only runner dependencies that refer to real checkouts or disk reserves.
function Assert-Prepared($Plan) {}
function Assert-Disk([string]$Drive, [long]$Required) {}
function Get-LaneRoot([int]$Number) { "$fixture/lane-$Number" }

function Write-FixtureFile([string]$Path, [string]$Value) {
    [IO.Directory]::CreateDirectory((Split-Path $Path)) | Out-Null
    [IO.File]::WriteAllText($Path, $Value)
}

function New-Fixture([string]$Name) {
    $script:fixture = "$tempRoot/$Name"
    $script:mainRoot = "$fixture/main"
    $script:run = "$fixture/run"
    $script:RunId = 'test'
    $script:source = "$(Get-LaneRoot 1)/Data/raw/derived/tile"
    $script:dest = "$mainRoot/Data/raw/derived/tile"
    foreach ($path in "$dest/world", "$run/tiles", "$run/logs", "$mainRoot/artifacts/locks") {
        [IO.Directory]::CreateDirectory($path) | Out-Null
    }
    foreach ($suffix in 'before','generated','done') { Write-FixtureFile "$run/tiles/tile.$suffix" "original-$suffix" }
    Write-RedoJson "$run/tiles/tile.json" @{ status='done'; updated_utc='2026-01-01T00:00:00Z' }
    Write-FixtureFile "$dest/world/chunk_0_0.glb" 'old-chunk'
    Write-FixtureFile "$dest/world/far_field.glb" 'old-skyline'
    Write-FixtureFile "$dest/local/keep.txt" 'destination-only'
    Write-FixtureFile "$source/local/auxiliary.txt" 'source-only'
    $high = New-Export 'chunk_0_0.glb'
    $high.low = New-Export 'chunk_0_0.low.glb'
    $high.instances = New-Export 'instances_0_0.json'
    $high.id = '0_0'
    $script:doc = @{
        schema='truck-sim-pl/world-manifest/1'; region='tile'; chunks=@($high)
        far_field=@{ High=(New-Export 'far_field.glb'); Low=(New-Export 'far_field.low.glb') }
    }
    $script:docPath = "$(Get-LaneRoot 1)/Data/Regions/tile/generated/world_manifest.json"
    [IO.Directory]::CreateDirectory((Split-Path $docPath)) | Out-Null
    Write-RedoJson $docPath $doc
}

function New-Export([string]$Name) {
    $path = "$source/world/$Name"
    Write-FixtureFile $path "new-$Name"
    @{
        file="Data/raw/derived/tile/world/$Name"
        bytes=(Get-Item -LiteralPath $path).Length
        sha256=(Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant()
    }
}

function Get-FixtureFiles([string]$Path) {
    Get-ChildItem -LiteralPath $Path -File -Recurse | Sort-Object FullName | ForEach-Object {
        ([IO.Path]::GetRelativePath($Path, $_.FullName).Replace('\','/') + ' ' + (Get-FileHash -LiteralPath $_.FullName).Hash)
    }
}

function Assert-Test([bool]$Condition, [string]$Message) {
    if (!$Condition) { throw $Message }
}

function Assert-Mark([bool]$Published) {
    Assert-Test ((Test-Path -LiteralPath "$run/tiles/tile.published") -eq $Published) 'Niezgodny .published'
    foreach ($suffix in 'before','generated','done') {
        Assert-Test ((Get-Content -LiteralPath "$run/tiles/tile.$suffix" -Raw) -ceq "original-$suffix") "Zmieniony .$suffix"
    }
    $status = (Get-Content -LiteralPath "$run/tiles/tile.json" -Raw | ConvertFrom-Json).status
    $expected = if ($Published) { 'published' } else { 'done' }
    Assert-Test ($status -ceq $expected) 'Niezgodny status JSON'
}

function Assert-Rejection([string]$Pattern) {
    $before = @(Get-FixtureFiles $dest) -join "`n"
    $message = try { Publish-RedoRun $plan; '' } catch { $_.Exception.Message }
    Assert-Test ($message -match $Pattern) "Brak wymaganej diagnozy ($Pattern). Komunikat: $message"
    Assert-Test ((@(Get-FixtureFiles $dest) -join "`n") -ceq $before) 'Zmieniono poprzednią publikację'
    Assert-Mark $false
    Write-Host $message
}

function Assert-Success {
    Assert-Mark $true
    foreach ($name in @(Get-FixtureFiles $source)) {
        Assert-Test ($name -cin @(Get-FixtureFiles $dest)) "Niezgodny plik źródła w celu: $name"
    }
    Assert-Test ((Get-Content -LiteralPath "$dest/local/keep.txt" -Raw) -ceq 'destination-only') 'Utracono plik spoza eksportu'
    Assert-Test (!(Test-Path -LiteralPath "$(Split-Path $dest)/.redo-publish-test.tile")) 'Pozostał katalog transakcji'
}

# Real robocopy for normal cases and the simulated bit-for-bit verification failure.
function robocopy {
    if ($script:copyFault) {
        Write-FixtureFile "$($args[1])/world/chunk_0_0.glb" 'partial'
        $global:LASTEXITCODE = $script:copyFault.Code
    }
    else {
        & robocopy.exe @args
        if ($script:corruptCopy -and $LASTEXITCODE -lt 8) {
            Write-FixtureFile "$($args[1])/world/far_field.glb" 'bad-far_field.glb'
        }
    }
}

$tempRoot = Join-Path ([IO.Path]::GetTempPath()) "redo-publish-test-$([guid]::NewGuid())"
try {
    $plan = @{ reserve_c_bytes=0; rows=@(@{ tile='tile'; lane=1; wait_for=@(); order=1 }) }
    New-Fixture 'missing-far'
    Remove-Item -LiteralPath "$source/world/far_field.glb"
    if ($Baseline) {
        $oldHash = (Get-FileHash -LiteralPath "$dest/world/far_field.glb").Hash
        Publish-RedoRun $plan
        Assert-Mark $true
        $same = $oldHash -eq (Get-FileHash -LiteralPath "$dest/world/far_field.glb").Hash
        Assert-Test $same 'Stary GLB powinien pozostać w wyniku odtworzenia usterki'
        Write-Host "BASELINE missing-far published=1 stale-far=1 old-hash-unchanged=1 destination-files=$(@(Get-FixtureFiles $dest).Count)"
        return
    }
    Assert-Rejection 'Brak pliku eksportu.*far_field\.glb'
    Write-Host "PASS missing-far published=0 previous-intact=1 destination-files=$(@(Get-FixtureFiles $dest).Count)"

    New-Fixture 'sha-mismatch'
    Write-FixtureFile "$source/world/far_field.glb" 'bad-far_field.glb'
    Assert-Rejection 'Rozbieżność zawartości.*SHA-256.*far_field\.glb'
    Write-Host 'PASS wrong-sha published=0 previous-intact=1'

    New-Fixture 'stray-destination'
    Write-FixtureFile "$dest/world/chunk_2_1.glb" 'obsolete'
    Assert-Rejection 'tylko w celu, bez jawnego wycofania.*chunk_2_1\.glb'
    Write-Host 'PASS unlisted-target published=0 previous-intact=1'

    New-Fixture 'complete'
    Publish-RedoRun $plan
    Assert-Success
    $files = @(Get-FixtureFiles $dest) -join "`n"
    Publish-RedoRun $plan
    Assert-Test ((@(Get-FixtureFiles $dest) -join "`n") -ceq $files) 'Ponowna publikacja zmieniła cel'
    Write-Host "PASS complete published=1 destination-files=$(@(Get-FixtureFiles $dest).Count) idempotent=1"

    New-Fixture 'retired'
    $doc.far_field.Remove('High')
    Write-RedoJson $docPath $doc
    Remove-Item -LiteralPath "$source/world/far_field.glb"
    Write-FixtureFile "$run/publish-retired/tile.json" '["world/far_field.glb"]'
    Publish-RedoRun $plan
    Assert-Success
    Assert-Test (!(Test-Path -LiteralPath "$dest/world/far_field.glb")) 'Stary GLB pozostał mimo wycofania'
    Write-Host "PASS retired published=1 stale-far=0 destination-files=$(@(Get-FixtureFiles $dest).Count)"

    New-Fixture 'conflicting-retirement'
    Write-FixtureFile "$run/publish-retired/tile.json" '["world/far_field.glb"]'
    Assert-Rejection 'nadal zadeklarowany.*far_field\.glb'
    Write-Host 'PASS conflicting-retirement published=0 previous-intact=1'

    New-Fixture 'copy-failure'
    $script:copyFault = @{ Code=8 }
    Assert-Rejection 'Błąd kopiowania.*robocopy 8'
    $script:copyFault = $null
    Publish-RedoRun $plan
    Assert-Success
    Write-Host 'PASS interrupted-copy first-published=0 previous-intact=1 retry-published=1'

    New-Fixture 'wrong-copy'
    $script:corruptCopy = $true
    Assert-Rejection 'Rozbieżność kopii publikacji.*far_field\.glb'
    $script:corruptCopy = $false
    Write-Host 'PASS wrong-copy robocopy-code=1 published=0 previous-intact=1'

    New-Fixture 'interrupted-swap'
    $transaction = "$(Split-Path $dest)/.redo-publish-test.tile"
    [IO.Directory]::CreateDirectory($transaction) | Out-Null
    [IO.Directory]::Move($dest, "$transaction/previous")
    Write-FixtureFile "$dest/world/far_field.glb" 'unconfirmed-new-tree'
    Remove-Item -LiteralPath "$source/world/far_field.glb"
    $message = try { Publish-RedoRun $plan; '' } catch { $_.Exception.Message }
    Assert-Test ($message -match 'Brak pliku eksportu.*far_field\.glb') 'Próba wznowienia powinna odrzucić wadliwe źródło'
    Assert-Test ((Get-Content -LiteralPath "$dest/world/far_field.glb" -Raw) -ceq 'old-skyline') 'Nie odtworzono starszej publikacji'
    Assert-Mark $false
    $null = New-Export 'far_field.glb'
    Publish-RedoRun $plan
    Assert-Success
    Write-Host 'PASS interrupted-swap previous-restored=1 retry-published=1'

    New-Fixture 'interrupted-cleanup'
    $transaction = "$(Split-Path $dest)/.redo-publish-test.tile"
    [IO.Directory]::CreateDirectory($transaction) | Out-Null
    [IO.Directory]::Move($dest, "$transaction/previous")
    & robocopy.exe $source $dest /E | Out-Null
    if ($LASTEXITCODE -ge 8) { throw 'Nie udało się przygotować opublikowanej atrapy' }
    Write-FixtureFile "$dest/local/keep.txt" 'destination-only'
    Write-FixtureFile "$run/tiles/tile.published" ''
    Publish-RedoRun $plan
    Assert-Success
    Write-Host 'PASS interrupted-cleanup published=1 status-reconciled=1 scratch-removed=1'
}
finally {
    $resolved = [IO.Path]::GetFullPath($tempRoot)
    $expected = [IO.Path]::GetFullPath((Join-Path ([IO.Path]::GetTempPath()) 'redo-publish-test-'))
    if ($resolved.StartsWith($expected, [StringComparison]::OrdinalIgnoreCase) -and [IO.Directory]::Exists($resolved)) {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
