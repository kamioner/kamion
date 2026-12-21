# Run from the worktree root. KTL_INPUT optionally points at a staged Q8 snapshot.
$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
$out='artifacts/codex-ktl-q9-10-s25'
New-Item -ItemType Directory -Force $out | Out-Null
Copy-Item artifacts/codex-ktl-q8-odbior-s25/compile.ps1 "$out/compile.ps1"
pwsh "$out/compile.ps1" > "$out/compile.log"
$inputs=@()
if ($env:KTL_INPUT) { $inputs+= $env:KTL_INPUT }
dotnet run --project tests/ktl/seams -- "$out/samples" @inputs > "$out/offline.txt"
scripts/cli-jobs/wgpy.cmd tests/ktl/seams/check.py "$out/samples" >> "$out/offline.txt"
Get-Content "$out/offline.txt"
