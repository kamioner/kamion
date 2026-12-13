$ErrorActionPreference='Stop'
$r='bialystok-bacieczki-lence'
$env:KAMION_ARTIFACTS_DIR=$PSScriptRoot
$b="$PSScriptRoot/lab"
$w='C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
foreach($d in 'art-source/truck','Data/raw/cc0'){
 robocopy $d "$b/$d" /E /XJ /XD .venv __pycache__ /NFL /NDL /NJH /NJS | Out-Null
 if($LASTEXITCODE -ge 8){throw $d}
}
(Get-Content scripts/import-region.ps1 -Raw).Replace("& uv run --project (Join-Path `$RepoRoot 'tools/worldgen') python","& '$w' -B") | Set-Content "$b/scripts/import-region.ps1"
subst L: $b
if($LASTEXITCODE){throw 'L zajęte'}
try {
 pwsh L:/scripts/import-region.ps1 -Region $r -BuildTarget Win64 -MaterialTier High
} finally {subst L: /D}
