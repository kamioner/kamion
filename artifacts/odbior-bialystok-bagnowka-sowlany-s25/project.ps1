$ErrorActionPreference='Stop'
$p="$PSScriptRoot/p"
git ls-files game art-source/vehicles Data/Vehicles | ForEach-Object {
 [IO.Directory]::CreateDirectory((Split-Path "$p/$_")) | Out-Null
 [IO.File]::Copy("$PWD/$_","$p/$_",$true)
}
$script="$p/scripts/import-region.ps1"
$wg='& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B'
(Get-Content scripts/import-region.ps1 -Raw).Replace("& uv run --project (Join-Path `$RepoRoot 'tools/worldgen') python",$wg).Replace("& uv run --project (Join-Path `$RepoRoot 'tools/worldgen')",$wg) | Set-Content $script
foreach($dir in 'art-source/truck','art-source/audio'){
 robocopy $dir "$p/$dir" /E /XJ /R:0 /W:0 /NFL /NDL /NJH
 if ($LASTEXITCODE -ge 8){throw $dir}
}
