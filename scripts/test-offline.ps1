<#
.SYNOPSIS
  Run both offline .NET test suites (tools/nav-runner and tools/controls-runner) in parallel, report PASS/FAIL.
.DESCRIPTION
  mistral-testy-offline-s25: one script that runs the two offline test projects side by side (two dotnet test
  child processes, waited on together), writes one log per suite plus a summary, and exits 0 only when both
  suites build and pass with zero failures. Run from the repo root of any checkout that has the game data
  (the worktree: nav tests read game/Assets/_Project/UI/Resources/CabDisplay/Nav and Data/Regions via the repo root).
.EXAMPLE
  pwsh scripts/test-offline.ps1
  pwsh scripts/test-offline.ps1 -OutDir artifacts/mistral-testy-offline-s25 -Configuration Release
.NOTES
  Exit codes: 0 = both suites green, 1 = at least one suite failed to build or has failing tests,
  2 = a suite produced no parseable summary. Logs: <OutDir>/<name>-<ts>.log, summary: <OutDir>/offline-tests-<ts>.md.
#>
param(
    [string]$OutDir,
    [ValidateSet('Debug', 'Release')] [string]$Configuration = 'Release'
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/env.ps1"
$ts = Get-Timestamp
if (-not $OutDir) { $OutDir = Join-Path $ArtifactsDir 'mistral-testy-offline-s25' }
New-Item -ItemType Directory -Force $OutDir | Out-Null

$suites = @(
    @{ Name = 'controls-runner'; Project = Join-Path $RepoRoot 'tools/controls-runner/Tests/ControlsTests.csproj' },
    @{ Name = 'nav-runner';      Project = Join-Path $RepoRoot 'tools/nav-runner/NavRunner.sln' }
)

$procs = @()
foreach ($s in $suites) {
    $log = Join-Path $OutDir "$($s.Name)-$ts.log"
    $s.Log = $log
    $p = Start-Process -PassThru -NoNewWindow -WorkingDirectory $RepoRoot `
        -FilePath 'dotnet' -ArgumentList @('test', $s.Project, '-c', $Configuration) `
        -RedirectStandardOutput $log -RedirectStandardError ($log + '.err')
    $s.Proc = $p
    $procs += $p
}
Wait-Process -Id ($procs | ForEach-Object Id)   # both suites run in parallel; wait for both

$failed = 0
$lines = @("# Offline test suites — $ts (config $Configuration, sha $(Get-GitShortSha))", '')
$lines += '| Zestaw | Exit | PASS | FAIL | Pominięte | Log |'
$lines += '|---|---|---|---|---|---|'
foreach ($s in $suites) {
    $text = if (Test-Path $s.Log) { Get-Content $s.Log -Raw } else { '' }
    if (Test-Path ($s.Log + '.err')) { $text += (Get-Content ($s.Log + '.err') -Raw) }
    # VSTest summaries, Polish and English, both formats:
    # "Powodzenie! — niepowodzenie: 0, powodzenie: 219, pominięto: 0, łącznie: 219"
    # "Przebieg testu zakończony powodzeniem." + "Łączna liczba testów: 219" + "Zakończone pomyślnie: 219"
    $fail = -1; $pass = -1; $skip = 0
    $m = [regex]::Match($text, '(?:niepowodzenie|Failed):\s*(\d+),\s*(?:powodzenie|Passed):\s*(\d+)(?:,\s*(?:pominięto|Skipped):\s*(\d+))?')
    if ($m.Success) {
        $fail = [int]$m.Groups[1].Value; $pass = [int]$m.Groups[2].Value
        if ($m.Groups[3].Success) { $skip = [int]$m.Groups[3].Value }
    } else {
        $mp = [regex]::Match($text, '(?:Zakończone pomyślnie|Passed!):\s*(\d+)')
        $mt = [regex]::Match($text, '(?:Łączna liczba testów|Total tests|Passed tests?):\s*(\d+)')
        if ($mp.Success -and $mt.Success) {
            $pass = [int]$mp.Groups[1].Value
            $ms = [regex]::Match($text, '(?:Pominięte|Skipped):\s*(\d+)')
            if ($ms.Success) { $skip = [int]$ms.Groups[1].Value }
            $fail = [int]$mt.Groups[1].Value - $pass - $skip
        }
    }
    $exit = $s.Proc.ExitCode
    if ($exit -ne 0 -or $fail -ne 0) { $failed++ }
    $lines += "| $($s.Name) | $exit | $pass | $fail | $skip | $($s.Log) |"
    if (-not $m.Success) { $lines += ''; $lines += "Brak podsumowania w logu $($s.Name) (build error?) — exit $exit, ostatnie linie:"; $lines += '```'; $lines += ($text -split "`r?`n" | Select-Object -Last 15); $lines += '```' }
}
$lines += ''
$lines += if ($failed -eq 0) { 'WYNIK: OK — oba zestawy zielone.' } else { "WYNIK: FAIL — $failed zestaw(y) nie przeszły." }
$summary = Join-Path $OutDir "offline-tests-$ts.md"
$lines | Set-Content -Path $summary -Encoding UTF8
$lines | Write-Output
if ($failed -ne 0) { exit 1 }
exit 0
