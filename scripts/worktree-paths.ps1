function Get-RegisteredWorktreePaths([string]$Repo) {
    $records = git -C $Repo -c core.quotePath=false worktree list --porcelain
    if ($LASTEXITCODE -ne 0) { throw "git worktree list failed: $Repo" }
    foreach ($record in $records) {
        if ($record.StartsWith('worktree ')) {
            [IO.Path]::GetFullPath($record.Substring('worktree '.Length))
        }
    }
}

function Assert-WorktreeName([string]$Name) {
    if ($Name -notmatch '^[a-z0-9](?:[a-z0-9._-]*[a-z0-9_-])?$' -or
        $Name -match '^(CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])(?:\.|$)') {
        throw "Invalid worktree name: $Name"
    }
}

function Get-PlainWorktreeDirectory([string]$Path) {
    try {
        $item = Get-Item -LiteralPath $Path -Force -ErrorAction Stop
    } catch [System.Management.Automation.ItemNotFoundException] {
        return
    }
    if (-not $item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Expected a directory without a reparse point: $Path"
    }
    $item
}
