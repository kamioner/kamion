param([switch]$Baseline)

$ErrorActionPreference = 'Stop'
$runtime = "$PSScriptRoot/../../artifacts/lead-s25/redo-runner/runtime.ps1"
. $runtime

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
    Write-Host 'PASS missing-far published=0 previous-intact=1'
}
finally {
    $resolved = [IO.Path]::GetFullPath($tempRoot)
    $expected = [IO.Path]::GetFullPath((Join-Path ([IO.Path]::GetTempPath()) 'redo-publish-test-'))
    if ($resolved.StartsWith($expected, [StringComparison]::OrdinalIgnoreCase) -and [IO.Directory]::Exists($resolved)) {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
