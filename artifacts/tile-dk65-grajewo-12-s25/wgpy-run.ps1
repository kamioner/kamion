param([Parameter(ValueFromRemainingArguments = $true)][string[]]$Args)
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd @Args
exit $LASTEXITCODE
