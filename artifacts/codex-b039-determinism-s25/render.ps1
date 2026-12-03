$ErrorActionPreference = 'Stop'
$matrix = Join-Path $PSScriptRoot 'matrix'
$blender = (Get-Command blender -ErrorAction Stop).Source
$renderer = 'tools/blender/world/render_control.py'
$renderSource = (Get-Content -LiteralPath $renderer -Raw).Replace('file_format = "JPEG"', 'file_format = "PNG"').Replace('{a.suffix}.jpg', '{a.suffix}.png')
foreach ($variant in @(@{Name='przed'; Run='seed-1-run-1'}, @{Name='po'; Run='seed-42-run-2'})) {
    $snapshot = Join-Path $matrix $variant.Run
    $localRenderer = Join-Path $snapshot 'tools/blender/world/render_control_b039.py'
    Set-Content -LiteralPath $localRenderer -Value $renderSource -Encoding utf8
    $destination = Join-Path $PSScriptRoot $variant.Name
    & $blender -b --factory-startup --python-exit-code 1 -P $localRenderer -- --region bialystok-industrial-c --out $destination --world-root "$snapshot/exports/world" --props-glb "$snapshot/exports/props/street_props.glb" --cams stretch_05_docks --res 900x506 --light both --samples 16 2>&1 | Tee-Object -FilePath "$PSScriptRoot/blender-$($variant.Name).log" | Select-Object -Last 12
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
}
