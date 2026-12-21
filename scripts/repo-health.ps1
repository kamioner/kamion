# repo-health.ps1 - audyt P-03: jedna szybka kontrola spojnosci repo (bez Unity, bez build_world).
#
# Uruchomienie:  pwsh scripts/repo-health.ps1 [-RepoRoot <sciezka>] [-LargeFileMB 50] [-Parallel 14] [-MaxList 40]
# Kod wyjścia:   0 = wszystkie kontrole zielone, 1 = znaleziono problemy, 2 = błąd uruchomienia.
#
# Kontrole (niezależne, uruchamiane równolegle jako ThreadJob; cel: okolo minuty na repo ~55k plików):
#   1. adr-numery      - unikalne numery ADR w docs/adr (pliki NNNN*.md; konwencja jak tools/docs/adr_index.py;
#                        DRAFT-* i README.md nie sa numerowane)
#   2. duze-pliki      - śledzone pliki > -LargeFileMB MB, których blob w gicie nie jest wskaznikiem LFS
#                        (wskaznik LFS ma ~130 B, wiec duzy blob = plik poza LFS)
#   3. pary-meta       - kazdy plik w game/Assets ma .meta i kazdy .meta ma plik lub katalog
#                        (dotfile jak .gitkeep sa ignorowane przez Unity i nie wymagaja .meta)
#   4. guidy           - powtorzone GUID w śledzonych plikach .meta
#   5. licencje-pliki  - pliki wskazane w docs/LICENSES.md istnieja na dysku (RepoRoot, docs/, oraz
#                        główny checkout dla worktree - tam zyja nieśledzone artifacts/)
#   6. sekrety         - wzorce kluczy/hasel w śledzonych plikach; raportuje TYLKO sciezka:linia, nigdy wartosc
#
# Log: artifacts/logs/repo-health-<timestamp>.log (w RepoRoot).

[CmdletBinding()]
param(
    [string]$RepoRoot = '',
    [double]$LargeFileMB = 50,
    [int]$Parallel = 14,
    [int]$MaxList = 40
)

if (-not $RepoRoot) { $RepoRoot = (Resolve-Path "$PSScriptRoot/..").Path }
$RepoRoot = (Resolve-Path -LiteralPath $RepoRoot).Path
$LargeFileLimitBytes = [long][math]::Floor($LargeFileMB * 1MB)

# Wzorce sekretow (ERE, case-insensitive). Uwaga: w regexie gita dziala \b, NIE dziala [[:<:]] .
$script:SecretPatterns = @(
    '-----BEGIN [A-Z ]*PRIVATE KEY-----',
    '\bAKIA[0-9A-Z]{16}\b',
    '\bAIza[0-9A-Za-z_\-]{35}\b',
    '\bgh[pousr]_[0-9A-Za-z]{36,}\b',
    '\bxox[baprs]-[0-9A-Za-z-]{10,}\b',
    '\bsk-[0-9A-Za-z]{20,}\b',
    '\beyJ[0-9A-Za-z_\-]{10,}\.[0-9A-Za-z_\-]{10,}\.[0-9A-Za-z_\-]{10,}\b',
    '\bBearer[[:space:]]+[A-Za-z0-9._~+/\-]{20,}={0,2}',
    '(api_?key|apikey|secret|passwd|password|client_secret|access_?token|auth_?token|refresh_?token|private_?token)[[:space:]]*[:=][[:space:]]*["''][^"''[:space:]]{6,}["'']'
)

function Invoke-GitLines {
    param([string]$Root, [string[]]$GitArgs)
    $out = & git -C $Root @GitArgs 2>$null
    if ($LASTEXITCODE -gt 1) { throw "git $($GitArgs -join ' ') -> exit $LASTEXITCODE" }
    if ($null -eq $out) { return @() }
    return @($out)
}

function New-Result {
    param([string]$Name, [string]$Info, [string[]]$Findings)
    return @{ Name = $Name; Info = $Info; Findings = @($Findings) }
}

# 1. Unikalne numery ADR.
function Find-AdrDuplicates {
    param([string]$Root, $Unused)
    $files = Invoke-GitLines $Root @('ls-files', '--', 'docs/adr')
    $byNumber = @{}
    $total = 0
    foreach ($f in $files) {
        $base = Split-Path $f -Leaf
        if ($base -eq 'README.md') { continue }
        if ($base -match '^(\d{4}[a-z]?)-.*\.md$') {
            $total++
            $n = $Matches[1]
            if (-not $byNumber.ContainsKey($n)) { $byNumber[$n] = @() }
            $byNumber[$n] += $base
        }
    }
    $findings = @()
    foreach ($n in ($byNumber.Keys | Sort-Object)) {
        if ($byNumber[$n].Count -gt 1) { $findings += "ADR ${n}: $($byNumber[$n] -join ', ')" }
    }
    return New-Result 'adr-numery' "$total plikow ADR" $findings
}

# 2. Śledzone pliki > limit, poza LFS (blob w gicie).
function Find-LargeTrackedFiles {
    param([string]$Root, [long]$LimitBytes)
    $ls = Invoke-GitLines $Root @('ls-files', '-s')
    $pathBySha = @{}
    $shas = [System.Collections.Generic.List[string]]::new()
    foreach ($line in $ls) {
        $tab = $line.IndexOf("`t")
        if ($tab -lt 0) { continue }
        $head = $line.Substring(0, $tab)
        $path = $line.Substring($tab + 1)
        $sha = ($head -split ' ')[1]
        $pathBySha[$sha] = $path
        $shas.Add($sha)
    }
    $sizes = $shas -join "`n" | & git -C $Root cat-file --batch-check='%(objectname) %(objectsize)' 2>$null
    if ($LASTEXITCODE -gt 1) { throw "git cat-file -> exit $LASTEXITCODE" }
    $findings = @()
    foreach ($line in @($sizes)) {
        if (-not $line) { continue }
        $parts = $line -split ' '
        if ($parts.Count -lt 2) { continue }
        $sha = $parts[0]; $size = [long]$parts[1]
        if ($size -gt $LimitBytes -and $pathBySha.ContainsKey($sha)) {
            $mb = [math]::Round($size / 1MB, 1)
            $findings += "$($pathBySha[$sha]) - ${mb} MB (blob w gicie, nie wskaznik LFS)"
        }
    }
    return New-Result 'duze-pliki' "limit $([math]::Round($LimitBytes/1MB,1)) MB, śledzonych plików: $($ls.Count)" $findings
}

# 3. Pary plik/.meta w game/Assets.
function Find-MetaPairIssues {
    param([string]$Root, $Unused)
    $files = Invoke-GitLines $Root @('ls-files', '--', 'game/Assets', 'game/Assets.meta')
    $set = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    $dirs = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($f in $files) {
        [void]$set.Add($f)
        $idx = $f.IndexOf('/')
        while ($idx -ge 0) {
            [void]$dirs.Add($f.Substring(0, $idx))
            $idx = $f.IndexOf('/', $idx + 1)
        }
    }
    $missing = @(); $orphan = @()
    foreach ($f in $files) {
        if ($f.EndsWith('.meta')) {
            $b = $f.Substring(0, $f.Length - 5)
            if (-not $set.Contains($b) -and -not $dirs.Contains($b)) { $orphan += $f }
        } else {
            $base = Split-Path $f -Leaf
            if ($base.StartsWith('.')) { continue }  # Unity ignoruje dotfile
            if (-not $set.Contains($f + '.meta')) { $missing += $f }
        }
    }
    $findings = @()
    foreach ($m in ($missing | Sort-Object)) { $findings += "brak .meta: $m" }
    foreach ($o in ($orphan | Sort-Object)) { $findings += "sierota .meta (brak pliku/katalogu): $o" }
    return New-Result 'pary-meta' "game/Assets: $($files.Count) ścieżek" $findings
}

# 4. Powtórzone GUID w śledzonych .meta.
function Find-DuplicateGuids {
    param([string]$Root, $Unused)
    $lines = Invoke-GitLines $Root @('grep', '-H', '-E', '^guid: [0-9a-f]{32}', '--', '*.meta')
    $byGuid = @{}
    foreach ($l in $lines) {
        if ($l -match '^(?<path>.+):guid: (?<guid>[0-9a-f]{32})$') {
            $g = $Matches['guid']
            if (-not $byGuid.ContainsKey($g)) { $byGuid[$g] = @() }
            $byGuid[$g] += $Matches['path']
        }
    }
    $findings = @()
    foreach ($g in ($byGuid.Keys | Sort-Object)) {
        if ($byGuid[$g].Count -gt 1) { $findings += "guid ${g}: $($byGuid[$g] -join '; ')" }
    }
    return New-Result 'guidy' "$($lines.Count) wpisów guid" $findings
}

# 5. Istnienie plików wskazanych w docs/LICENSES.md.
#    Ścieżka może być względem repo, docs/ lub podkatalogu (wtedy rozwiązywana po sufiksie
#    względem śledzonych plików); główny checkout (dla worktree) jako fallback dla nieśledzonych (artifacts/).
function Find-MissingLicenseFiles {
    param([string]$Root, $Unused)
    $licPath = Join-Path $Root 'docs/LICENSES.md'
    if (-not (Test-Path -LiteralPath $licPath)) {
        return New-Result 'licencje-pliki' 'brak docs/LICENSES.md' @('brak docs/LICENSES.md')
    }
    $text = Get-Content -LiteralPath $licPath -Raw
    $mainRoot = $Root
    $common = (& git -C $Root rev-parse --path-format=absolute --git-common-dir 2>$null)
    if ($LASTEXITCODE -eq 0 -and $common) {
        $common = "$common".Trim()
        if ($common -match '[/\\]\.git$') { $mainRoot = Split-Path $common -Parent }
    }
    $tracked = Invoke-GitLines $Root @('ls-files')
    # Indeks sufiksów śledzonych ścieżek (k ostatnich komponentów, k<=4) — O(1) na kandydata.
    $suffixIndex = @{}
    foreach ($t in $tracked) {
        $comps = $t.ToLowerInvariant() -split '/'
        $n = $comps.Count
        $maxK = [Math]::Min(4, $n)
        for ($k = 1; $k -le $maxK; $k++) {
            $key = "$k|" + (($comps[($n - $k)..($n - 1)]) -join '/')
            if (-not $suffixIndex.ContainsKey($key)) { $suffixIndex[$key] = 0 }
            $suffixIndex[$key]++
        }
    }
    $cands = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($m in [regex]::Matches($text, '`([^`\r\n]+)`')) { [void]$cands.Add($m.Groups[1].Value) }
    foreach ($m in [regex]::Matches($text, '\]\(([^)\s]+)\)')) { [void]$cands.Add($m.Groups[1].Value) }
    $skipChars = [char[]]'<>…{}*?:"| '
    $missing = @(); $checked = 0; $bySuffix = 0
    foreach ($c in ($cands | Sort-Object)) {
        if ($c -match '^(https?://|mailto:|#)') { continue }
        $c2 = ($c -split '#')[0]
        if (-not $c2 -or $c2.EndsWith('/')) { continue }
        if ($c2.Contains('xx')) { continue }                          # wzorce typu GPS_Bxx_ii.wav
        $bad = $false
        foreach ($ch in $skipChars) { if ($c2.Contains($ch)) { $bad = $true; break } }
        if ($bad) { continue }                                         # placeholdery <id>, {a,b}, kotwice :NN
        if ($c2 -notmatch '\.[A-Za-z0-9]{1,6}$') { continue }          # musi mieć rozszerzenie pliku
        if ($c2 -match '\.[0-9]+$') { continue }                       # wersje typu 1.0, nie rozszerzenia
        if ($c2 -notmatch '^(\.\./|[A-Za-z0-9_.-]+/)') { continue }   # zakotwiczona ścieżka
        if ($c2 -match '^[A-Za-z0-9.-]+\.[A-Za-z]{2,}/') { continue } # fragment URL-a (domena/...)
        $checked++
        $paths = @()
        if ($c2.StartsWith('../')) {
            $paths += (Join-Path $Root "docs/$c2")
            $paths += (Join-Path $mainRoot "docs/$c2")
        } else {
            $paths += (Join-Path $Root $c2)
            $paths += (Join-Path $Root "docs/$c2")
            if ($mainRoot -ne $Root) {
                $paths += (Join-Path $mainRoot $c2)
                $paths += (Join-Path $mainRoot "docs/$c2")
            }
        }
        $exists = $false
        foreach ($p in $paths) { if (Test-Path -LiteralPath $p) { $exists = $true; break } }
        if (-not $exists -and $c2.Contains('/')) {
            # ścieżka względna do podkatalogu: rozwiąż po sufiksie (od pełnej długości do samej nazwy pliku)
            $comps = $c2.ToLowerInvariant() -split '/'
            $startK = [Math]::Min(4, $comps.Count)
            for ($k = $startK; $k -ge 1 -and -not $exists; $k--) {
                $key = "$k|" + (($comps[($comps.Count - $k)..($comps.Count - 1)]) -join '/')
                if ($suffixIndex.ContainsKey($key)) { $exists = $true; $bySuffix++ }
            }
        }
        if (-not $exists) { $missing += $c2 }
    }
    $findings = @()
    foreach ($m in $missing) { $findings += "brak pliku wskazanego w docs/LICENSES.md: $m" }
    return New-Result 'licencje-pliki' "sprawdzono $checked ścieżek z docs/LICENSES.md ($bySuffix rozwiązanych po sufiksie)" $findings
}

# 6. Fragment skanu sekretów (jedna paczka ścieżek; wartości nigdy nie opuszczają tej funkcji).
#    Wzorce ida plikiem (-f), bo cudzysłowy w wzorcach sa psute przy przekazywaniu przez argv.
function Invoke-SecretScanChunk {
    param([string]$Root, [hashtable]$Pack)
    $grepArgs = @('grep', '-n', '-H', '-I', '-i', '-E', '--full-name', '-f', $Pack.PatternFile)
    $grepArgs += '--'
    foreach ($prefix in $Pack.Prefixes) { $grepArgs += $prefix }
    $lines = Invoke-GitLines $Root $grepArgs
    $findings = @()
    foreach ($l in $lines) {
        $parts = $l -split ':', 3
        if ($parts.Count -ge 2 -and $parts[1] -match '^\d+$') { $findings += "$($parts[0]):$($parts[1])" }
    }
    return New-Result $Pack.Name "część $($Pack.Index)/$($Pack.Total) ($($Pack.Prefixes.Count) grup ścieżek)" $findings
}

# --- lib mode dla ThreadJob (funkcje powyżej, main poniżej) ---
if ($env:REPO_HEALTH_LIB -eq '1') { return }

$ErrorActionPreference = 'Stop'
$sw = [System.Diagnostics.Stopwatch]::StartNew()
$report = [System.Collections.Generic.List[string]]::new()
function Write-Report([string]$s) { $report.Add($s); Write-Host $s }

try {
    $gitVersion = (& git --version 2>$null)
    if (-not $gitVersion) { throw 'brak git w PATH' }
    Invoke-GitLines $RepoRoot @('rev-parse', '--git-dir') | Out-Null
} catch {
    Write-Host "[FAIL] repo-health: $RepoRoot nie jest repozytorium git albo brak git ($_)"
    exit 2
}

Write-Report "repo-health: root=$RepoRoot git=$gitVersion"
Write-Report "kontrole rownolegle: -Parallel $Parallel, limit duzych plikow: $LargeFileMB MB"

# Podzial skanu sekretow na paczki: grupy po katalogach (Data/Regions i artifacts rozbijane glebiej),
# pakowane zachlannie do $Parallel paczek.
$allFiles = Invoke-GitLines $RepoRoot @('ls-files')
$groupCount = @{}
foreach ($f in $allFiles) {
    $parts = $f -split '/'
    if ($parts.Count -eq 1) { $key = $f }
    elseif ($parts[0] -eq 'Data' -and $parts[1] -eq 'Regions' -and $parts.Count -ge 3) { $key = "$($parts[0])/$($parts[1])/$($parts[2])" }
    elseif ($parts[0] -eq 'Data' -or $parts[0] -eq 'artifacts') { $key = "$($parts[0])/$($parts[1])" }
    else { $key = $parts[0] }
    if (-not $groupCount.ContainsKey($key)) { $groupCount[$key] = 0 }
    $groupCount[$key]++
}
$chunks = foreach ($i in 0..($Parallel - 1)) { New-Object System.Collections.Generic.List[string] }
$chunkLoad = foreach ($i in 0..($Parallel - 1)) { 0 }
foreach ($g in ($groupCount.GetEnumerator() | Sort-Object Value -Descending)) {
    $minIdx = 0
    for ($i = 1; $i -lt $Parallel; $i++) { if ($chunkLoad[$i] -lt $chunkLoad[$minIdx]) { $minIdx = $i } }
    $chunks[$minIdx].Add($g.Key)
    $chunkLoad[$minIdx] += $g.Value
}

$init = [scriptblock]::Create('$env:REPO_HEALTH_LIB = "1"; . "' + ($PSCommandPath -replace "'", "''") + '"')
$jobScript = { param($r, $fn, $p) & $fn $r $p }

# Plik z wzorcami sekretów (omija problem cudzysłowów w argv natywnym).
$patternFile = Join-Path ([IO.Path]::GetTempPath()) "repo-health-patterns-$PID.txt"
$script:SecretPatterns | Out-File -FilePath $patternFile -Encoding utf8

$jobs = [System.Collections.Generic.List[object]]::new()
$checks = @(
    @{ Fn = 'Find-AdrDuplicates';       Param = $null },
    @{ Fn = 'Find-LargeTrackedFiles';   Param = $LargeFileLimitBytes },
    @{ Fn = 'Find-MetaPairIssues';      Param = $null },
    @{ Fn = 'Find-DuplicateGuids';      Param = $null },
    @{ Fn = 'Find-MissingLicenseFiles'; Param = $null }
)
foreach ($c in $checks) {
    $jobs.Add((Start-ThreadJob -InitializationScript $init -ScriptBlock $jobScript -ArgumentList @($RepoRoot, $c.Fn, $c.Param)))
}
$total = $chunks.Count
for ($i = 0; $i -lt $chunks.Count; $i++) {
    if ($chunks[$i].Count -eq 0) { continue }
    $pack = @{ Name = 'sekrety'; Index = ($i + 1); Total = $total; Prefixes = $chunks[$i].ToArray(); PatternFile = $patternFile }
    $jobs.Add((Start-ThreadJob -InitializationScript $init -ScriptBlock $jobScript -ArgumentList @($RepoRoot, 'Invoke-SecretScanChunk', $pack)))
}

$results = @()
foreach ($j in $jobs) {
    try {
        $r = Receive-Job $j -Wait -AutoRemoveJob
        foreach ($item in @($r)) { if ($item) { $results += $item } }
    } catch {
        $results += @{ Name = 'job'; Info = ''; Findings = @("kontrola nie zwrocila wyniku: $($_.Exception.Message)") }
    }
}
$sw.Stop()

# Agregacja fragmentów skanu sekretów pod jedną kontrolą.
$secretFindings = @(); $secretParts = 0
foreach ($r in ($results | Where-Object { $_.Name -eq 'sekrety' })) { $secretFindings += $r.Findings; $secretParts++ }
$results = @($results | Where-Object { $_.Name -ne 'sekrety' })
$results += @{ Name = 'sekrety'; Info = "wzorców: $($script:SecretPatterns.Count), paczek: $secretParts"; Findings = @($secretFindings) }

$failCount = 0
foreach ($r in ($results | Sort-Object Name)) {
    if (@($r.Findings).Count -gt 0) {
        $failCount++
        Write-Report "[FAIL] $($r.Name) - ustalenia: $(@($r.Findings).Count) ($($r.Info))"
        $shown = 0
        foreach ($f in @($r.Findings)) {
            if ($shown -ge $MaxList) { break }
            Write-Report "  - $f"
            $shown++
        }
        if (@($r.Findings).Count -gt $MaxList) { Write-Report "  - ... i jeszcze $(@($r.Findings).Count - $MaxList)" }
    } else {
        Write-Report "[ OK ] $($r.Name) ($($r.Info))"
    }
}
$elapsed = [math]::Round($sw.Elapsed.TotalSeconds, 1)
Write-Report "SUMMARY: kontroli: $($results.Count), z ustaleniami: $failCount, czas: ${elapsed} s"
$exitCode = if ($failCount -gt 0) { 1 } else { 0 }
Write-Report "EXIT: $exitCode"

try {
    $logDir = Join-Path $RepoRoot 'artifacts/logs'
    if (-not (Test-Path -LiteralPath $logDir)) { New-Item -ItemType Directory -Path $logDir -Force | Out-Null }
    $stamp = (Get-Date).ToString('yyyyMMdd-HHmmss')
    $logFile = Join-Path $logDir "repo-health-$stamp.log"
    $report | Out-File -FilePath $logFile -Encoding utf8
    Write-Host "log: $logFile"
} catch {
    Write-Host "nie zapisano logu: $_"
}

Remove-Item -LiteralPath $patternFile -ErrorAction SilentlyContinue

exit $exitCode
