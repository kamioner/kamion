param([string]$Path, [string]$Name, [string]$Root)
$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath "$Path/.git" -PathType Leaf)) {
    throw "Missing linked worktree at $Path"
}
$common = git -C $Path rev-parse --path-format=absolute --git-common-dir
if ($LASTEXITCODE -ne 0 -or (Resolve-Path $common).Path -ne (Resolve-Path "$Root/.git").Path) {
    throw "Unexpected repository at $Path"
}
$branch = git -C $Path branch --show-current
if ($LASTEXITCODE -ne 0 -or $branch -cne $Name) {
    throw "Expected branch $Name at $Path"
}
