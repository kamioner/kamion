# Build #4 (s24): import pipelined behind wave 6 - each region is imported as soon as its wave-7 tile is done
# (Data/Regions/<r> copied from the wave worktree), then after wave final DONE: reset copies, merge
# origin/regen-wave-7-s24, re-import regions whose world_manifest changed, InstallBatch, check scenes, EditMode, build.
param([switch]$NoBuild)
$env:Path=[Environment]::GetEnvironmentVariable('Path','Machine')+';'+[Environment]::GetEnvironmentVariable('Path','User')
$env:PYTHONIOENCODING='utf-8'
$w='C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build'
$wv='C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\regen-wave-7-s24'
$wo="$wv\artifacts\regen-wave-7-s24"
Set-Location $w
. ./scripts/env.ps1
$fb="$w\artifacts\full-build-5-s24"; $st="$fb\chain.status"
New-Item -ItemType Directory -Force "$fb\manifests" | Out-Null
"start $(Get-Date -Format s) $(git log --oneline -1)" | Add-Content $st
function Slot-Unity([scriptblock]$b) {
  while (Test-Path C:\Users\matma\Documents\Claude\kamion\artifacts\locks\PHONE_RUN) { Start-Sleep 60 }
  pwsh scripts/unity-slot.ps1 -Acquire -Owner full-build-5-s24 | Out-Null
  try { & $b } finally { pwsh scripts/unity-slot.ps1 -Release -Owner full-build-5-s24 | Out-Null }
}
function Import-One($r, $tag) {
  $t0=Get-Date
  Slot-Unity { pwsh scripts/import-region.ps1 -Region $r -BuildTarget Win64 *> "$fb\import-$r$tag.log"; $script:c=$LASTEXITCODE }
  "import$tag $r exit=$c secs=$([int]((Get-Date)-$t0).TotalSeconds) $(Get-Date -Format s)" | Add-Content $st
  return $c
}
function ManSha($r) { $p="$w\Data\Regions\$r\generated\world_manifest.json"; if (Test-Path $p) { (Get-FileHash $p -Algorithm SHA256).Hash } else { 'missing' } }
$fresh = @('bialystok-industrial-c','bialystok-maczka','tykocin')
$regions = @($fresh) + @(Get-Content "$wo\queue.txt" | Where-Object { $_.Trim() })
"regions=$($regions.Count) (wave-7 order)" | Add-Content $st
$fail = 0
$done = @{}
foreach ($m in (Select-String $st -Pattern '^import (\S+) exit=(\d+)' -ErrorAction SilentlyContinue)) { $done[$m.Matches[0].Groups[1].Value] = 1; if ($m.Matches[0].Groups[2].Value -ne '0') { $fail++ } }
foreach ($r in $fresh) { if (-not $done.ContainsKey($r)) { $done[$r]=1; ManSha $r | Set-Content "$fb\manifests\$r.sha"; if ((Import-One $r '') -ne 0) { $fail++ } } }
while ($done.Count -lt $regions.Count) {
  if (Test-Path "$fb\STOP") { "STOP" | Add-Content $st; exit 1 }
  # last wave line per tile wins (a redo, chain=R, supersedes a failed build)
  $last = [ordered]@{}
  foreach ($m in (Select-String "$wo\chain.status" -Pattern 'tile=(\S+) build_exit=(\d+) route_exit=(\d+)' -ErrorAction SilentlyContinue)) { $last[$m.Matches[0].Groups[1].Value] = $m.Matches[0].Groups[2].Value }
  $next = $null
  foreach ($k in $last.Keys) { if (-not $done.ContainsKey($k) -and $last[$k] -eq '0') { $next = $k; break } }
  if (-not $next) {
    $waveOver = (Select-String "$wo\final.status" -Pattern '^\S+ committed ' -Quiet -ErrorAction SilentlyContinue)
    if ($waveOver) { foreach ($k in $regions) { if (-not $done.ContainsKey($k)) { "wave tile $k not built (last build_exit=$($last[$k])) -> FAIL" | Add-Content $st; $done[$k] = 1; $fail++ } }; break }
    Set-Content "$fb\wait.status" "$(Get-Date -Format s) waiting for a finished wave tile ($($done.Count)/$($regions.Count) imported)"; Start-Sleep 60; continue
  }
  $r = $next; $done[$r] = 1
  robocopy "$wv\Data\Regions\$r" "$w\Data\Regions\$r" /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
  ManSha $r | Set-Content "$fb\manifests\$r.sha"
  if ((Import-One $r '') -ne 0) { $fail++ }
}
"imports done fails=$fail $(Get-Date -Format s)" | Add-Content $st
# wait for the wave final (links, catalog, QA, commit+push)
while (-not (Select-String "$wo\final.status" -Pattern '^\S+ committed ' -Quiet -ErrorAction SilentlyContinue)) { Set-Content "$fb\wait.status" "$(Get-Date -Format s) waiting wave final commit"; Start-Sleep 60 }
git checkout -- Data/Regions game/ProjectSettings/EditorBuildSettings.asset game/ProjectSettings/QualitySettings.asset art-source/world 2>$null
git clean -fdq -- Data/Regions
git fetch -q origin
git merge --no-edit regen-wave-7-s24 *> "$fb\merge-wave7.log"
$mc=$LASTEXITCODE
if ($mc -ne 0) { git checkout --ours STATUS.md 2>$null; git add STATUS.md; git commit -qm "Merge regen-wave-7-s24 into build/win (STATUS.md = build/win)" }
git merge-base --is-ancestor regen-wave-7-s24 HEAD; $anc=$LASTEXITCODE
"merge wave7 exit=$mc ancestor=$anc $(git log --oneline -1) $(Get-Date -Format s)" | Add-Content $st
if ($anc -ne 0) { "stopped (merge not ancestor)" | Add-Content $st; exit 1 }
$redo = @($regions | Where-Object { (ManSha $_) -ne ((Get-Content "$fb\manifests\$_.sha" -ErrorAction SilentlyContinue) -as [string]).Trim() })
"manifest mismatch after merge: $($redo.Count) [$($redo -join ',')]" | Add-Content $st
foreach ($r in $redo) { if ((Import-One $r '-redo') -ne 0) { $fail++ } }
$t0=Get-Date
Slot-Unity { $script:c = Invoke-UnityBatch -LogFile "$fb\unity-InstallBatch.log" -BuildTarget Win64 -NoQuit -Arguments @('-executeMethod','Game.World.Import.WorldTruckInstaller.InstallBatch') }
"InstallBatch exit=$c secs=$([int]((Get-Date)-$t0).TotalSeconds) $(Get-Date -Format s)" | Add-Content $st
git checkout -- art-source/world 2>$null
uv run --no-project python scripts/check-build-scenes.py --regions d67-full --require-tiles --require-high *> "$fb\check-build-scenes.log"
"check-build-scenes exit=$LASTEXITCODE $(Get-Date -Format s)" | Add-Content $st
$t0=Get-Date
Slot-Unity { pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 *> "$fb\EditMode.log"; $script:c=$LASTEXITCODE }
"EditMode exit=$c secs=$([int]((Get-Date)-$t0).TotalSeconds) $(Get-Date -Format s)" | Add-Content $st
git status --porcelain --untracked-files=no > "$fb\post-tests-dirty.txt"
git diff > "$fb\post-tests.diff"
git checkout -- art-source/world game/ProjectSettings/EditorBuildSettings.asset game/ProjectSettings/QualitySettings.asset 2>$null
if ($NoBuild -or $fail -gt 0) { "stopped before build (fails=$fail NoBuild=$NoBuild)" | Add-Content $st; exit 1 }
$dirty = git status --porcelain --untracked-files=no
if ($dirty) { "dirty before build: $($dirty -join '; ')" | Add-Content $st; git diff > "$fb\pre-build.diff"; "stopped (dirty)" | Add-Content $st; exit 1 }
while (Test-Path C:\Users\matma\Documents\Claude\kamion\artifacts\locks\PHONE_RUN) { Start-Sleep 60 }
$t0=Get-Date
& ./scripts/build-windows.ps1 -Slot -SlotOwner full-build-5-s24 -Regions d67-full *> "$fb\build-windows.log"
"build exit=$LASTEXITCODE secs=$([int]((Get-Date)-$t0).TotalSeconds) $(Get-Date -Format s)" | Add-Content $st
"done $(Get-Date -Format s)" | Add-Content $st
