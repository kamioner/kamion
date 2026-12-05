$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path "$PSScriptRoot/../..").Path
$workspace = Join-Path $repo 'artifacts'
$name = 'fixture-repin-' + [guid]::NewGuid().ToString('N')
$fixture = Join-Path $workspace $name
$setup = Join-Path $fixture 'game/Assets/_Project/Editor/Setup'
$assets = Join-Path $fixture 'game/Assets/_Generated'
$scenes = @(
    (Join-Path $assets 'World/01-first.unity'),
    (Join-Path $assets 'World/02-second.unity')
)
$script = Join-Path $repo 'scripts/repin-generated-guids.ps1'
$checks = [Collections.Generic.List[object]]::new()

function Assert-Probe([bool]$Passed, [string]$Case) {
    $checks.Add([pscustomobject]@{ case = $Case; passed = $Passed })
}

function Invoke-Repin {
    $log = & pwsh -NoProfile -File $script -Root $fixture 2>&1
    [pscustomobject]@{ code = $LASTEXITCODE; log = ($log -join "`n") }
}

function Get-Hashes([string[]]$Paths) {
    (Get-FileHash -LiteralPath $Paths -Algorithm SHA256).Hash -join ','
}

function Reset-Fixture {
    foreach ($pin in $pins) {
        Set-Content -LiteralPath $pin.prefab -Value '%YAML 1.1'
        Set-Content -LiteralPath $pin.meta -Value "fileFormatVersion: 2`nguid: $($pin.old)"
    }
    foreach ($scene in $scenes) {
        $refs = foreach ($pin in $pins) { "  m_SourcePrefab: {fileID: 100100000, guid: $($pin.old), type: 3}" }
        Set-Content -LiteralPath $scene -Value $refs
    }
}

function Get-RefCount([string[]]$Paths, [string]$Guid) {
    @(Select-String -LiteralPath $Paths -SimpleMatch "guid: $Guid").Count
}

try {
    New-Item -ItemType Directory -Force -Path $setup, (Join-Path $assets 'World') | Out-Null
    foreach ($file in 'DrivingVehiclePrefabs.cs', 'TruckAssetBuilder.cs', 'TrailerAssetBuilder.cs') {
        Copy-Item -LiteralPath (Join-Path $repo "game/Assets/_Project/Editor/Setup/$file") -Destination $setup
    }
    $source = Get-Content -LiteralPath (Join-Path $setup 'DrivingVehiclePrefabs.cs') -Raw
    $pins = @(
        @{ name = 'Tractor'; path = 'Truck/Tractor4x2_TRAKT.prefab'; old = '11111111111111111111111111111111' },
        @{ name = 'Trailer'; path = 'Trailer/Trailer_Curtainsider_Art.prefab'; old = '22222222222222222222222222222222' }
    )
    foreach ($pin in $pins) {
        $pin.prefab = Join-Path $assets $pin.path
        $pin.meta = $pin.prefab + '.meta'
        $pin.target = [regex]::Match($source, "$($pin.name)Guid = `"([0-9a-f]{32})`"").Groups[1].Value
        if (-not $pin.target) { throw "Missing $($pin.name) GUID in fixture source" }
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $pin.prefab) | Out-Null
    }

    foreach ($pin in $pins) {
        Reset-Fixture
        $other = $pins | Where-Object name -ne $pin.name
        # Exercise the trailer failure independently of the tractor's pass, and vice versa.
        Set-Content -LiteralPath $other.meta -Value "fileFormatVersion: 2`nguid: $($other.target)"
        foreach ($scene in $scenes) {
            $content = Get-Content -LiteralPath $scene -Raw
            Set-Content -LiteralPath $scene -Value $content.Replace($other.old, $other.target) -NoNewline
        }

        $before = Get-Hashes @($scenes[1], $pin.meta)
        $lock = [IO.File]::OpenRead($scenes[1])
        try { $failed = Invoke-Repin }
        finally { $lock.Dispose() }
        Assert-Probe ($failed.code -eq 1 -and $failed.log.Contains('02-second.unity')) "$($pin.name): report failed second scene"
        Assert-Probe ((Get-Hashes @($scenes[1], $pin.meta)) -eq $before) "$($pin.name): preserve locked scene and old meta"
        Assert-Probe ((Get-RefCount $scenes[0] $pin.target) -eq 1) "$($pin.name): first scene written before failure"

        $retry = Invoke-Repin
        $oldRefs = Get-RefCount $scenes $pin.old
        $newRefs = Get-RefCount $scenes $pin.target
        $pinnedMeta = Get-RefCount $pin.meta $pin.target
        Assert-Probe ($retry.code -eq 0 -and $oldRefs -eq 0 -and $newRefs -eq 2 -and $pinnedMeta -eq 1) "$($pin.name): retry (code=$($retry.code), old=$oldRefs, new=$newRefs, pinned meta=$pinnedMeta)"

        $paths = $scenes + $pins.meta
        $after = Get-Hashes $paths
        $repeat = Invoke-Repin
        Assert-Probe ($repeat.code -eq 0 -and (Get-Hashes $paths) -eq $after) "$($pin.name): repeat preserves all four SHA-256 hashes"
    }

    Reset-Fixture
    $trailer = $pins[1]
    Remove-Item -LiteralPath $trailer.prefab
    $metaBefore = Get-Hashes $trailer.meta
    $missing = Invoke-Repin
    Assert-Probe ($missing.code -eq 0 -and $missing.log.Contains("skip (not built): Assets/_Generated/$($trailer.path)") -and
        (Get-Hashes $trailer.meta) -eq $metaBefore -and (Get-RefCount $scenes $trailer.old) -eq 2 -and
        (Get-RefCount $scenes $pins[0].target) -eq 2) 'Missing trailer with orphaned meta: skip trailer, pin tractor'

    $checks | ConvertTo-Json
    $failures = @($checks | Where-Object { -not $_.passed })
    if ($failures.Count) { throw "$($failures.Count) GUID regression checks failed" }
}
finally {
    if (Test-Path -LiteralPath $fixture -PathType Container) {
        $resolvedFixture = (Resolve-Path -LiteralPath $fixture).ProviderPath
        $expectedFixture = Join-Path (Resolve-Path -LiteralPath $workspace).ProviderPath $name
        if ($resolvedFixture -ne $expectedFixture) { throw "Unexpected fixture path: $resolvedFixture" }
        Remove-Item -LiteralPath $resolvedFixture -Recurse -Force
    }
}
