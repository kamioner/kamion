param([int]$From)
$ErrorActionPreference='Stop'
if ((git branch --show-current) -ne 'codex-post12-integ4-s25') { throw 'Błędna gałąź' }
$dir='artifacts/codex-post12-integ4-s25'
$jobs=@(254..272 | Where-Object {$_ -ne 265})
foreach($n in ($jobs | Where-Object {$_ -ge $From})) {
  $b="codex-b$n-s25"
  $next=$jobs[[array]::IndexOf($jobs,$n)+1]
  $output=git merge --no-ff --no-commit $b 2>&1
  $output | Add-Content -Encoding utf8 "$dir/scalenia.txt"
  if ($output -match 'Already up to date') { continue }
  git rev-parse -q --verify MERGE_HEAD | Out-Null
  if ($LASTEXITCODE -ne 0) {throw "Merge $b nie rozpoczął się: $output"}
  $conflicts=@(git diff --name-only --diff-filter=U)
  "$b : $($conflicts -join ', ')" | Add-Content -Encoding utf8 "$dir/konflikty.txt"
  if ($conflicts -contains 'STATUS.md') {git checkout --ours -- STATUS.md; git add -- STATUS.md}
  $protected=@(git diff HEAD --name-only -- game/ProjectSettings game/Packages ':(glob)**/*.asmdef' ':(glob)Data/Regions/*/generated/**' Data/raw/derived docs/owner/BACKLOG-S21.md docs/owner/ODBIOR-12.md)
  if ($protected -or (git diff --cached --diff-filter=D --name-only -- ':(glob)**/*.meta')) {throw "Chronione ścieżki $b : $protected"}
  if (git diff --name-only --diff-filter=U) {git status --short | Where-Object {$_ -match '^(AA|UU|UD|DU|DD|AU|UA)'}; exit 2}
  $command=if($next){"git merge --no-ff --no-commit codex-b$next-s25"}else{'cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py'}
  Add-Content -Encoding utf8 STATUS.md "`n- Scalono $b. Następny krok: $command."
  git add -- STATUS.md
  git diff --cached --check
  if ($LASTEXITCODE -ne 0) {throw "Błąd git diff --check: $b"}
  git commit -m "wip(post12-integ4): scal B-$n"
  if ($LASTEXITCODE -ne 0) {throw "Błąd commita: $b"}
}
