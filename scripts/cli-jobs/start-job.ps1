# Start a delegated CLI job in its own worktree. Usage:
#   pwsh scripts/cli-jobs/start-job.ps1 -Name neon-x-s24 -Tool neon|mistral|codex (codex: -Model gpt-6.2-sol) [-CopyDerived] [-Model gemini-4-neon-high] [-MaxPrice 3] [-TimeLimit 5400]
# Prompt: artifacts/<Name>/task.md (RULES.md is prepended). Output: artifacts/<Name>/cli.log, cli.status (exit=...).
param([Parameter(Mandatory)][ValidatePattern('^[a-zA-Z0-9_][a-zA-Z0-9_.-]*$')][string]$Name, [ValidateSet('neon','mistral','codex','grok')][string]$Tool = 'neon', [switch]$CopyDerived,
      [string]$Model = 'gemini-4-neon-high', [double]$MaxPrice = 3, [int]$TimeLimit = 5400)
$ErrorActionPreference = 'Stop'
$common = git -C $PSScriptRoot rev-parse --path-format=absolute --git-common-dir
if ($LASTEXITCODE -ne 0) { throw "Cannot locate repository for $PSScriptRoot" }
$R = Split-Path -Parent $common
Set-Location -LiteralPath $R
$o = "$R\artifacts\$Name"; New-Item -ItemType Directory -Force $o | Out-Null
$wt = Join-Path $R ".claude/worktrees/$Name"
if (-not (Test-Path $wt)) {
    # worktree może być na innym dysku (D:/E: kamion-wt) — weź ścieżkę z git worktree list
    $hit = git -C $R worktree list --porcelain | Select-String -Pattern '^worktree ' | ForEach-Object { $_.Line.Substring(9) } | Where-Object { (Split-Path $_ -Leaf) -eq $Name } | Select-Object -First 1
    if ($hit) { $wt = [IO.Path]::GetFullPath($hit) }
}
if (-not (Test-Path $wt)) {
    $a = @('-NoProfile','-File','scripts/new-agent-worktree.ps1','-Name',$Name,'-NoLibrary'); if ($CopyDerived) { $a += '-CopyDerived' }
    pwsh @a *> "$o\worktree.log"
    if ($LASTEXITCODE -ne 0) { throw "Worktree $Name failed ($LASTEXITCODE), see $o\worktree.log" }
    # new-agent-worktree może założyć worktree na D:/E: — ponownie ustal ścieżkę
    if (-not (Test-Path $wt)) {
        $hit = git -C $R worktree list --porcelain | Select-String -Pattern '^worktree ' | ForEach-Object { $_.Line.Substring(9) } | Where-Object { (Split-Path $_ -Leaf) -eq $Name } | Select-Object -First 1
        if ($hit) { $wt = [IO.Path]::GetFullPath($hit) }
    }
}
& "$PSScriptRoot/assert-job-worktree.ps1" $wt $Name $R
$prompt = "Worktree: $wt (gałąź $Name). Nazwa zadania: $Name.`n`n" + (Get-Content "$R\scripts\cli-jobs\RULES.md" -Raw) + "`n`n" + (Get-Content "$o\task.md" -Raw)
Set-Content "$o\prompt.full.md" $prompt -Encoding utf8
$runner = "$o\run.ps1"
if ($Tool -eq 'neon') {
@"
`$ErrorActionPreference = 'Stop'
& '$PSScriptRoot/assert-job-worktree.ps1' '$wt' '$Name' '$R'
Set-Location -LiteralPath '$wt'
`$p = Get-Content '$o\prompt.full.md' -Raw
& 'C:\Users\matma\AppData\Local\agy\bin\agy.exe' -p `$p --model $Model --dangerously-skip-permissions --add-dir '$wt' *> '$o\cli.log'
"exit=`$LASTEXITCODE `$(Get-Date -Format s)" | Out-File '$o\cli.status'
Get-ChildItem '$R\artifacts\locks\heavy-slots' -Filter '$Name*.slot' -EA SilentlyContinue | Remove-Item -Force
"@ | Set-Content $runner -Encoding utf8
} elseif ($Tool -eq 'codex') {
# Konto Codex: artifacts/lead-s25/codex-home.txt (np. C:\Users\matma\.codex-2 = drugie konto); brak pliku = domyślne ~/.codex
$codexHome = ''; $chf = Join-Path $R 'artifacts\lead-s25\codex-home.txt'
if (Test-Path $chf) { $codexHome = (Get-Content $chf -TotalCount 1).Trim() }
$chLine = if ($codexHome) { "`$env:CODEX_HOME = '$codexHome'" } else { '' }
Set-Content (Join-Path $o 'codex-home.txt') ($(if ($codexHome) { $codexHome } else { 'default' }))
@"
`$ErrorActionPreference = 'Stop'
& '$PSScriptRoot/assert-job-worktree.ps1' '$wt' '$Name' '$R'
Set-Location -LiteralPath '$wt'
$chLine
Get-Content '$o\prompt.full.md' -Raw | codex exec --skip-git-repo-check -m $Model -c service_tier=fast --dangerously-bypass-approvals-and-sandbox -C '$wt' - *> '$o\cli.log'
"exit=`$LASTEXITCODE `$(Get-Date -Format s)" | Out-File '$o\cli.status'
Get-ChildItem '$R\artifacts\locks\heavy-slots' -Filter '$Name*.slot' -EA SilentlyContinue | Remove-Item -Force
"@ | Set-Content $runner -Encoding utf8
} elseif ($Tool -eq 'grok') {
# Grok Build CLI (właściciel 19.12: zalogowany, bez limitu). Model domyślny CLI, chyba że -Model grok-*.
$gm = if ($Model -like 'grok*') { "-m $Model" } else { '' }
@"
`$ErrorActionPreference = 'Stop'
& '$PSScriptRoot/assert-job-worktree.ps1' '$wt' '$Name' '$R'
Set-Location -LiteralPath '$wt'
`$p = Get-Content '$o\prompt.full.md' -Raw
& 'C:\Users\matma\.grok\bin\grok.exe' -p `$p $gm --cwd '$wt' --always-approve --max-turns 200 *> '$o\cli.log'
"exit=`$LASTEXITCODE `$(Get-Date -Format s)" | Out-File '$o\cli.status'
Get-ChildItem '$R\artifacts\locks\heavy-slots' -Filter '$Name*.slot' -EA SilentlyContinue | Remove-Item -Force
"@ | Set-Content $runner -Encoding utf8
} else {
@"
`$ErrorActionPreference = 'Stop'
& '$PSScriptRoot/assert-job-worktree.ps1' '$wt' '$Name' '$R'
Set-Location -LiteralPath '$wt'
& 'C:\Users\matma\.local\bin\vibe.exe' --prompt-file '$o\prompt.full.md' --workdir '$wt' --max-price $MaxPrice --time-limit $TimeLimit --output-dir '$o\vibe-out' --auto-approve *> '$o\cli.log'
"exit=`$LASTEXITCODE `$(Get-Date -Format s)" | Out-File '$o\cli.status'
Get-ChildItem '$R\artifacts\locks\heavy-slots' -Filter '$Name*.slot' -EA SilentlyContinue | Remove-Item -Force
"@ | Set-Content $runner -Encoding utf8
}
$p = Start-Process pwsh -ArgumentList '-NoProfile','-File',$runner -WindowStyle Hidden -PassThru
"started $Name tool=$Tool pid=$($p.Id) $(Get-Date -Format s)" | Tee-Object "$o\cli.status"
