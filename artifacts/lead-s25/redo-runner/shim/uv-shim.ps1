$ErrorActionPreference = 'Stop'
if ($args.Count -lt 4 -or $args[0] -cne 'run' -or $args[1] -cne '--project' -or
    [IO.Path]::GetFullPath($args[2]) -ne (Join-Path (Get-Location).Path 'tools/worldgen')) {
    throw 'Adapter importu obsługuje uv run --project <tor>/tools/worldgen [python] skrypt.'
}
$index = if ($args[3] -ceq 'python') { 4 } else { 3 }
if ($args.Count -le $index -or (Split-Path -Leaf $args[$index]) -notin 'cc0_fetch.py','build_all.py') {
    throw 'Import wymaga gotowych GLB i trasy. Adapter przepuszcza tylko przygotowanie CC0/PBR.'
}
if (!(Test-Path -LiteralPath $env:KAMION_REDO_WGPY -PathType Leaf)) { throw 'Brak wgpy.cmd.' }
$pythonArgs = $args[$index..($args.Count - 1)]
& $env:KAMION_REDO_WGPY @pythonArgs
exit $LASTEXITCODE
