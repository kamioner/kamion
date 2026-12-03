# Windows integration test. The primary checkout and all shared data are synthetic.
param(
    [ValidatePattern('^[a-zA-Z]$')][string]$Drive = 'E',
    [switch]$ExplicitDrive,
    [switch]$Local
)
$ErrorActionPreference = 'Stop'
$repo = git -C $PSScriptRoot rev-parse --show-toplevel
if ($LASTEXITCODE -ne 0) { throw 'Cannot locate the repository for the fixture' }
$name = 'wt-drive-test-' + [guid]::NewGuid().ToString('N').Substring(0, 12)
$fixture = [IO.Path]::GetFullPath((Join-Path $repo "artifacts/$name"))
$alias = Join-Path $fixture ".claude/worktrees/$name"
$physical = if ($Local) { $alias } else { "${Drive}:\kamion-wt\$name" }
$previousDrive = $env:KAMION_WT_DRIVE

function Invoke-Git {
    git -C $fixture @args
    if ($LASTEXITCODE -ne 0) { throw "Git fixture command failed: $args" }
}

$copies = 'Data/raw/cc0', 'art-source/world/cc0/_raw', 'art-source/world/megascans',
          'art-source/truck/interior/export', 'game/Assets/_Generated', 'game/Library'
$materialRoot = 'art-source/world/materials'
$materialPngs = @(
    "$materialRoot/set-a/High/T_BaseColor.png"
    "$materialRoot/set-a/Medium/T_BaseColor.png"
    "$materialRoot/set-b/Low/T_Normal.png"
)
$rectifiedRoot = 'artifacts/sbs-gate3/rectified'
$b133Copies = $materialPngs + @("$rectifiedRoot/frame.png", "$rectifiedRoot/nested/frame.jpg")
$b133Excluded = @(
    "$materialRoot/set-a/High/local.txt"
    "$materialRoot/set-a/High/nested/unrelated.png"
    "$materialRoot/set-a/Preview/unrelated.png"
    "$materialRoot/_renders/unrelated.png"
    'artifacts/sbs-gate3/unrelated.png'
)
$shared = 'derived', 'gugik', 'osm', 'refs', 'mapillary', 'fab', 'nmt-grajewo-2025', 'gugik-wave21'
New-Item -ItemType Directory -Path "$fixture/scripts/cli-jobs" | Out-Null
try {
    Invoke-Git init -q -b main
    foreach ($script in 'new-agent-worktree.ps1', 'worktree-paths.ps1', 'repin-generated-guids.ps1',
                        'cli-jobs/rmwt.ps1', 'cli-jobs/RULES.md') {
        Copy-Item -LiteralPath (Join-Path $repo "scripts/$script") -Destination "$fixture/scripts/$script"
    }
    # Redirect the production launcher's fixed checkout root into the fixture.
    $launcher = Get-Content -Raw -LiteralPath (Join-Path $repo 'scripts/cli-jobs/start-job.ps1')
    $launcherRoot = 'C:\Users\matma\Documents\Claude\kamion'
    if (-not $launcher.Contains("'$launcherRoot'")) { throw 'Cannot isolate the launcher checkout root' }
    $launcher.Replace($launcherRoot, $fixture) |
        Set-Content -LiteralPath "$fixture/scripts/cli-jobs/start-job.ps1"
    $setup = 'game/Assets/_Project/Editor/Setup'
    New-Item -ItemType Directory -Path "$fixture/$setup" | Out-Null
    foreach ($file in 'DrivingVehiclePrefabs.cs', 'TruckAssetBuilder.cs', 'TrailerAssetBuilder.cs') {
        Copy-Item -LiteralPath (Join-Path $repo "$setup/$file") -Destination "$fixture/$setup/$file"
    }
    Invoke-Git add -- scripts game
    Invoke-Git -c user.name=WorktreeTest -c user.email=worktree-test@example.invalid commit -qm fixture
    $originalHead = Invoke-Git rev-parse HEAD
    foreach ($path in $copies + @($shared | ForEach-Object { "Data/raw/$_" })) {
        New-Item -ItemType Directory -Path "$fixture/$path" | Out-Null
        Set-Content -LiteralPath "$fixture/$path/probe.txt" -Value $path
    }
    foreach ($path in $b133Copies + $b133Excluded) {
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent "$fixture/$path") | Out-Null
        Set-Content -LiteralPath "$fixture/$path" -Value $path
        (Get-Item -LiteralPath "$fixture/$path").LastWriteTimeUtc = [datetime]::UnixEpoch.AddYears(50)
    }
    $job = "$fixture/artifacts/$name"
    New-Item -ItemType Directory -Path $job | Out-Null
    Set-Content -LiteralPath "$job/task.md" -Value 'Synthetic launcher test.'

    # Intercept CLI dispatch while testing both the existing and the auto-created alias.
    function Start-Process {
        param($FilePath, $ArgumentList, $WindowStyle, [switch]$PassThru)
        $runner = Get-Content -LiteralPath $ArgumentList[-1]
        if ($runner[0] -ne "Set-Location '$alias'") { throw "Unexpected runner path: $($runner[0])" }
        Push-Location
        try {
            & ([scriptblock]::Create($runner[0]))
            $branch = git branch --show-current
            if ($LASTEXITCODE -ne 0 -or $branch -ne $name) { throw 'Runner cannot access the branch via the alias' }
        } finally {
            Pop-Location
        }
        Write-Host "start-job runner reached $alias (CLI dispatch intercepted)"
        [pscustomobject]@{ Id = $PID }
    }
    if ($Local) {
        $env:KAMION_WT_DRIVE = $null
    } elseif ($ExplicitDrive) {
        $env:KAMION_WT_DRIVE = 'invalid'
        & "$fixture/scripts/new-agent-worktree.ps1" -Name $name -Drive $Drive
    } else {
        $env:KAMION_WT_DRIVE = $Drive
    }
    Push-Location
    try {
        & "$fixture/scripts/cli-jobs/start-job.ps1" -Name $name -Tool codex
    } finally {
        Pop-Location
        if (Test-Path -LiteralPath "$job/worktree.log") { Get-Content -LiteralPath "$job/worktree.log" }
    }
    $aliasItem = Get-Item -LiteralPath $alias
    if ($Local) {
        if ($aliasItem.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Local checkout is a reparse point' }
    } elseif ($aliasItem.LinkType -ne 'Junction' -or $aliasItem.LinkTarget -ne $physical) {
        throw 'Wrong worktree alias'
    }
    $list = Invoke-Git worktree list --porcelain
    $list
    if ("worktree $($physical.Replace('\', '/'))" -notin $list) { throw 'Git did not register the physical path' }
    foreach ($path in $copies) {
        if ((Get-Content -LiteralPath "$physical/$path/probe.txt") -ne $path) { throw "Missing copy: $path" }
    }
    foreach ($path in $b133Copies) {
        if (-not (Test-Path -LiteralPath "$physical/$path" -PathType Leaf)) { throw "B-133 missing copy: $path" }
        $source = Get-Item -LiteralPath "$fixture/$path"
        $dest = Get-Item -LiteralPath "$physical/$path"
        if ($source.LastWriteTimeUtc -ne $dest.LastWriteTimeUtc -or
            (Get-FileHash -LiteralPath $source.FullName).Hash -ne (Get-FileHash -LiteralPath $dest.FullName).Hash) {
            throw "B-133 copy changed content or timestamp: $path"
        }
        Set-Content -LiteralPath $dest.FullName -Value 'worktree edit'
        if ((Get-Content -LiteralPath $source.FullName) -ne $path) { throw "B-133 source changed: $path" }
        "B-133 copied privately: $path"
    }
    foreach ($path in $b133Excluded) {
        if (Test-Path -LiteralPath "$physical/$path") { throw "B-133 copied unrelated file: $path" }
    }
    "B-133 excluded $($b133Excluded.Count) unrelated files"
    foreach ($path in $shared) {
        $link = Get-Item -LiteralPath "$physical/Data/raw/$path"
        $target = [IO.Path]::GetFullPath((Join-Path $fixture "Data/raw/$path"))
        if ($link.LinkType -ne 'Junction' -or $link.LinkTarget -ne $target) { throw "Wrong shared link: $path" }
    }

    $deepDir = "$physical/deep/a/b/c/d/e/f"
    New-Item -ItemType Directory -Path $deepDir | Out-Null
    New-Item -ItemType Junction -Path "$deepDir/shared" -Target "$fixture/Data/raw/derived" | Out-Null
    $wrongAlias = "$alias-wrong"
    New-Item -ItemType Junction -Path $wrongAlias -Target $physical | Out-Null
    try {
        & "$fixture/scripts/cli-jobs/rmwt.ps1" -Names "$name-wrong" -DryRun
        throw 'rmwt accepted an alias pointing to a different worktree'
    } catch {
        if ($_.Exception.Message -notlike 'Unexpected worktree junction target:*') { throw }
        'rmwt rejected an alias pointing to a different worktree'
    } finally {
        [IO.Directory]::Delete($wrongAlias, $false)
    }
    $plan = & "$fixture/scripts/cli-jobs/rmwt.ps1" -Names $name -DryRun
    $plan
    $unlinkCount = @($plan -like 'would unlink *').Count
    $expectedLinks = $shared.Count + 1 + [int](-not $Local)
    if ($unlinkCount -ne $expectedLinks) { throw "Unexpected dry-run link count: $unlinkCount" }
    if ((Get-Item -LiteralPath "$deepDir/shared").LinkType -ne 'Junction' -or
        -not (Test-Path -LiteralPath "$alias/Data/raw/derived/probe.txt") -or
        (Invoke-Git worktree list --porcelain) -notcontains "worktree $($physical.Replace('\', '/'))") {
        throw 'Dry-run changed the worktree'
    }

    & "$fixture/scripts/cli-jobs/rmwt.ps1" -Names $name
    $remaining = Invoke-Git worktree list --porcelain
    if (@($remaining -like 'worktree *').Count -ne 1 -or
        (Get-Item -LiteralPath $alias -ErrorAction SilentlyContinue) -or
        (Test-Path -LiteralPath $physical)) { throw 'Worktree or alias still exists' }
    if ((Invoke-Git rev-parse HEAD) -ne $originalHead -or (Invoke-Git branch --show-current) -ne 'main' -or
        (Invoke-Git status --porcelain --untracked-files=no) -or -not (Invoke-Git branch --list $name)) {
        throw 'Unexpected branch or tracked file changes'
    }
    foreach ($path in $copies + @($shared | ForEach-Object { "Data/raw/$_" })) {
        if ((Get-Content -LiteralPath "$fixture/$path/probe.txt") -ne $path) { throw "Primary data changed: $path" }
    }
    foreach ($path in $b133Copies + $b133Excluded) {
        if ((Get-Content -LiteralPath "$fixture/$path") -ne $path) { throw "B-133 primary data changed: $path" }
    }
    "PASS: $($copies.Count) copies, $($shared.Count) shared junctions, nested junction, dry-run, launcher and removal"
} finally {
    $env:KAMION_WT_DRIVE = $previousDrive
    if ((Test-Path -LiteralPath $physical) -or (Get-Item -LiteralPath $alias -ErrorAction SilentlyContinue)) {
        Write-Warning "Fixture retained for diagnosis: $fixture and $physical"
    } else {
        # This freshly created fixture has ordinary directories and no junctions left.
        Remove-Item -LiteralPath $fixture -Recurse -Force
    }
}
