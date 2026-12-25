# Remove a registered agent worktree after integration. The branch is kept.
# Example: pwsh scripts/cli-jobs/rmwt.ps1 -Names job-a,job-b -DryRun
param(
    [Parameter(Mandatory)][string[]]$Names,
    [switch]$DryRun
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../worktree-paths.ps1')
$registered = @(Get-RegisteredWorktreePaths (Join-Path $PSScriptRoot '../..'))
$root = $registered[0]
$claude = Join-Path $root '.claude'
$aliases = Join-Path $claude 'worktrees'
$null = Get-PlainWorktreeDirectory $claude
$null = Get-PlainWorktreeDirectory $aliases
$protected = 'agent-a1e9a7a0a869fb425', 'agent-a492e5af856a32ed3', 'agent-a435aae21b16ad528', 'win-build', 'build12-s25',
    'regen-wave-16-s25', 'regen-wave-18-s25', 'tile-bialystok-dojlidy-gorne-s25',
    'codex-kafle-komplet-s25', 'codex-odbior-kursow-s25','codex-odbior-nowe-kafle-s25','codex-pomiar-bez-zdjec-s25','codex-kafle-poprawki-s25','codex-luk-wiadukt-s25','codex-odbior-13-s25','codex-fala-s26'

foreach ($name in $Names) {
    Assert-WorktreeName $name
    if ($name -in $protected) { "$name PROTECTED - skip"; continue }
    $aliasPath = Join-Path $aliases $name
    $aliasItem = Get-Item -LiteralPath $aliasPath -Force -ErrorAction SilentlyContinue
    if (-not $aliasItem) { "$name missing"; continue }

    $worktree = $aliasPath
    $external = $aliasItem.LinkType -eq 'Junction'
    if ($external) {
        $worktree = [IO.Path]::GetFullPath($aliasItem.LinkTarget)
        if ($worktree -notmatch '^[a-z]:\\kamion-wt\\[^\\]+$' -or
            [IO.Path]::GetFileName($worktree) -ne $name) {
            throw "Unexpected worktree junction target: $aliasPath -> $worktree"
        }
        $storage = Split-Path -Parent $worktree
        $null = Get-PlainWorktreeDirectory $storage
    }
    if ($worktree -eq $root -or $worktree -notin $registered) {
        throw "Path is not a registered linked worktree: $worktree"
    }
    if (-not (Get-PlainWorktreeDirectory $worktree)) { throw "Worktree directory is missing: $worktree" }

    # Enumerate one level at a time. Never ask a recursive command to walk a reparse point.
    $pending = [System.Collections.Generic.Stack[string]]::new()
    $links = [System.Collections.Generic.List[System.IO.FileSystemInfo]]::new()
    $pending.Push($worktree)
    while ($pending.Count -gt 0) {
        foreach ($item in Get-ChildItem -LiteralPath ($pending.Pop()) -Force) {
            if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) {
                if ($item.LinkType -notin 'Junction', 'SymbolicLink') {
                    throw "Unsupported reparse point: $($item.FullName)"
                }
                $links.Add($item)
            } elseif ($item.PSIsContainer) {
                $pending.Push($item.FullName)
            }
        }
    }

    foreach ($link in $links) {
        if ($DryRun) {
            "would unlink $($link.FullName)"
        } elseif ($link.PSIsContainer) {
            [IO.Directory]::Delete($link.FullName, $false)
        } else {
            [IO.File]::Delete($link.FullName)
        }
    }
    if ($DryRun) {
        "would remove git worktree $worktree"
        if ($external) { "would unlink $aliasPath" }
        continue
    }

    git -C $root worktree remove --force --force $worktree
    if ($LASTEXITCODE -ne 0) { throw "git worktree remove failed: $worktree" }
    # Keep the alias available for retries until the physical worktree has been removed.
    if ($external) { [IO.Directory]::Delete($aliasPath, $false) }
    "$name removed ($worktree)"
}
