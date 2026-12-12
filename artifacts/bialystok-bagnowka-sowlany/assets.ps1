$ErrorActionPreference='Stop'
$p="$PSScriptRoot/p"
foreach($dir in 'art-source/world','Data/raw/cc0','Data/raw/fab','Data/Plans'){
 robocopy $dir "$p/$dir" /E /XJ /R:0 /W:0 /NFL /NDL /NJH
 if ($LASTEXITCODE -ge 8){throw $dir}
}
git ls-files Data/Regions/*/overrides.yaml Data/Regions/*/route_endpoints.json Data/build_regions.json | ForEach-Object {
 [IO.Directory]::CreateDirectory((Split-Path "$p/$_")) | Out-Null
 [IO.File]::Copy("$PWD/$_","$p/$_",$true)
}
