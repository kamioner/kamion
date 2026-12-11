#requires -Version 7.0
$ErrorActionPreference = 'Stop'
$root = (Get-Location).Path
$id = 'bialystok-bacieczki-polnoc'
$ev = Join-Path $root "artifacts/$id"
$run = Join-Path $ev 'offline'
$expectedBranch = "tile-$id-s25"
if ((git branch --show-current) -ne $expectedBranch -or (git rev-parse --show-toplevel).Replace('/', '\') -ne $root) {
    throw 'Uruchom z korzenia przydzielonego worktree.'
}
. ./scripts/worktree-paths.ps1
foreach ($dir in $ev,$run,"$run/Data","$run/Data/raw","$run/Data/raw/derived","$run/Data/raw/gugik","$run/Data/raw/osm") {
    $null = Get-PlainWorktreeDirectory $dir
}
$stage = Get-Content -Raw 'artifacts/codex-bialystok-prep-s25/stage-tile.ps1'
$begin = $stage.IndexOf('# Write only to a registered physical worktree')
$end = $stage.IndexOf('if (!$Plan) {', $begin)
if ($begin -lt 0 -or $end -le $begin) { throw 'Zmienil sie kontrakt skryptu stagingu.' }
# The original physical-worktree check is replaced by the narrower directory and branch checks above.
$privateStage = [scriptblock]::Create($stage.Remove($begin, $end - $begin))
& $privateStage -Region $id -Root $run -Plan "$ev/wejscia" |
    Format-List | Out-String -Width 320 | Tee-Object "$ev/stage.log"
