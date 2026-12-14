function Invoke-WorldPython {
 if ($args[0] -ne 'run' -or $args[3] -ne 'python') {throw 'Unexpected uv call'}
 $params=$args[4..($args.Length-1)]
 cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B -X utf8 @params
}
Set-Alias -Name uv -Value Invoke-WorldPython -Scope Local
& ./scripts/import-region.ps1 -Region bialystok-skorupy -Tiers High -MaterialTier High -BuildTarget Win64
exit $LASTEXITCODE
