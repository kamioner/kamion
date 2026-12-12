<#
.SYNOPSIS
  Tester helper (ADR 0271): pack the Kamion player logs, crash reports and basic PC info into one zip on the Desktop.
.DESCRIPTION
  Runs on a tester's PC, not in the repo: it does NOT dot-source scripts/env.ps1 and works in Windows PowerShell 5.1
  (shipped with Windows 10/11) as well as PowerShell 7. scripts/package-windows.py copies it into the player zip
  as collect-logs.ps1 together with Zbierz-logi.cmd (double-click launcher).
  Collected (only what exists):
    %USERPROFILE%\AppData\LocalLow\<Company>\<Product>\Player.log, Player-prev.log, diag\ (summary.json, frametimes.csv)
      (Unity manual 6000.3 "Log files reference": Windows player log location)
    %TMP%\<Company>\<Product>\Crashes\  (newest -MaxCrashes folders; Unity 6000.3 CrashReporting.crashReportFolder)
    %LOCALAPPDATA%\CrashDumps\Kamion*.dmp (newest -MaxDumps files up to -MaxDumpMB each; Windows Error Reporting
      LocalDumps, off by default; larger / older ones are only listed in system.txt)
    system.txt: Windows version, CPU, RAM, GPU name/driver/VRAM, displays, free disk space, game folder + exe SHA256
    dxdiag.txt only with -DxDiag (slow, ~30 s; contains more hardware detail)
  Privacy: the Windows user and computer names are masked as <user> / <pc> in text, including paths.
  Anonymization preserves build identity fields, JSON keys and literals, and the numeric frame timing CSV.
  nothing is uploaded anywhere — the tester sends the zip manually. Crash dumps (*.dmp) are binary and are NOT
  anonymized (they can contain the Windows user name in paths); -NoCrashes excludes entire Unity reports
  (including text) and WER dumps.
  system.txt identifies the collector package separately from each Player log's own [BOOT] build identity (ADR 0276).
.PARAMETER LogFile
  Exact path passed to the game with -logFile. Adds logs/Launcher.log alongside the default logs.
  No search or fallback. Check the recorded UTC write time and log contents to confirm the session.
.EXAMPLE
  powershell -NoProfile -ExecutionPolicy Bypass -File collect-logs.ps1
  powershell -NoProfile -ExecutionPolicy Bypass -File collect-logs.ps1 -LogFile "D:\logs\session A.log"
  powershell -NoProfile -ExecutionPolicy Bypass -File collect-logs.ps1 -DxDiag -OutDir D:\
.NOTES
  Exit 0 = zip written (even if no log exists yet: then system.txt says so); 1 = collection, anonymization or zip creation failed.
#>
param(
    [string]$Company = 'woogitsugames',   # ProjectSettings.asset companyName
    [string]$Product = 'Kamion',          # ProjectSettings.asset productName
    [string]$OutDir = '',                 # default: Desktop
    [int]$MaxCrashes = 5,
    [string]$DumpDir = '',                # default: %LOCALAPPDATA%\CrashDumps (Windows Error Reporting LocalDumps)
    [int]$MaxDumps = 2,
    [int]$MaxDumpMB = 1024,               # larger dumps (full dumps) are listed in system.txt, not copied
    [switch]$NoCrashes,                   # review #134 P2-2: crash dumps are not anonymized
    [switch]$DxDiag,
    [switch]$NoAnonymize,
    [string]$LogFile
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2

$ts = Get-Date -Format 'yyyyMMdd-HHmmss'
if (-not $OutDir) { $OutDir = [Environment]::GetFolderPath('Desktop') }
if (-not (Test-Path $OutDir)) { $OutDir = $env:TEMP }
$stage = Join-Path $env:TEMP "kamion-logs-$ts-$([guid]::NewGuid().ToString('N'))"
$bootIdentityPattern = '^\[BOOT\] Kamion \S+ \(([0-9a-f]{7,40})(?:-dirty)?\) content=([0-9a-f]{12})(?=\s|$)'

function Copy-IfExists([string]$src, [string]$dst) {
    $label = $src
    if ($NoCrashes) { $label = 'logs/' + [IO.Path]::GetFileName($src) }
    if (Test-Path -LiteralPath $src) {
        Copy-Item -LiteralPath $src -Destination $dst -Recurse -Force
        $notes.Add("copied  $label")
        return $true
    }
    $notes.Add("missing $label")
    return $false
}

function Get-PlayerLogIdentity([string]$path) {
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { return 'missing' }
    $identity = $null
    $reader = $null
    try {
        $reader = [IO.File]::OpenText($path)
        while ($null -ne ($line = $reader.ReadLine())) {
            if ($line -cnotmatch '^\[BOOT\] Kamion(?:\s|$)') { continue }
            if ($line -notmatch $bootIdentityPattern) {
                return 'unknown (incomplete or invalid [BOOT] identity)'
            }
            $candidate = "git $($Matches[1].ToLowerInvariant()) content $($Matches[2].ToLowerInvariant())"
            if ($identity -and $identity -ne $candidate) { return 'unknown (conflicting [BOOT] identities)' }
            $identity = $candidate
        }
    } catch { return 'unknown (log unreadable)' }
    finally { if ($reader) { $reader.Dispose() } }
    if ($identity) { return $identity }
    return 'unknown (no [BOOT] identity)'
}

$failureMessage = 'Nie udało się zebrać logów'
try {
    New-Item -ItemType Directory -Force $stage | Out-Null

    $logDir = Join-Path $env:USERPROFILE "AppData\LocalLow\$Company\$Product"
    $crashDir = Join-Path $env:TEMP "$Company\$Product\Crashes"
    $notes = New-Object System.Collections.Generic.List[string]

    # ---------------------------------------------------------------- logs
    $logOut = Join-Path $stage 'logs'
    New-Item -ItemType Directory -Force $logOut | Out-Null
    foreach ($f in 'Player.log', 'Player-prev.log') { [void](Copy-IfExists (Join-Path $logDir $f) (Join-Path $logOut $f)) }
    [void](Copy-IfExists (Join-Path $logDir 'diag') (Join-Path $logOut 'diag'))

    # ---------------------------------------------------------------- crash reports (newest first)
    if ($NoCrashes) { $notes.Add("skipped Unity Crashes (-NoCrashes)") }
    elseif (Test-Path -LiteralPath $crashDir) {
        $crashOut = Join-Path $stage 'crashes'
        New-Item -ItemType Directory -Force $crashOut | Out-Null
        Get-ChildItem -LiteralPath $crashDir -Directory | Sort-Object LastWriteTime -Descending | Select-Object -First $MaxCrashes |
            ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $crashOut $_.Name) -Recurse -Force; $notes.Add("crash   $($_.Name)") }
    } else { $notes.Add("missing $crashDir (no crash so far)") }

    # ---------------------------------------------------------------- Windows crash dumps (WER LocalDumps, newest first)
    # JAK-GRAC-PC: the D3D12 crash of 16.11 left only %LOCALAPPDATA%\CrashDumps\Kamion.exe.<pid>.dmp. WER writes there only
    # when LocalDumps is enabled (Microsoft: off by default). Same privacy rule as above: binary, not anonymized.
    if ($NoCrashes) { $DumpDir = 'WER CrashDumps' }
    elseif (-not $DumpDir) { $DumpDir = Join-Path $env:LOCALAPPDATA 'CrashDumps' }
    if ($NoCrashes) { $notes.Add("skipped $DumpDir (-NoCrashes)") }
    elseif (Test-Path -LiteralPath $DumpDir) {
        $dumps = @(Get-ChildItem -LiteralPath $DumpDir -File -Filter 'Kamion*.dmp' | Sort-Object LastWriteTime -Descending)
        if ($dumps.Count -eq 0) { $notes.Add("none    $DumpDir\Kamion*.dmp") }
        $dumpOut = Join-Path $stage 'crashdumps'
        $taken = 0
        foreach ($d in $dumps) {
            $mb = [math]::Round($d.Length / 1MB, 1)
            if ($taken -ge $MaxDumps) { $notes.Add("dump    $($d.Name) $mb MB $($d.LastWriteTime.ToString('s')) not copied (-MaxDumps $MaxDumps)"); continue }
            if ($d.Length -gt ($MaxDumpMB * 1MB)) { $notes.Add("dump    $($d.Name) $mb MB not copied (> -MaxDumpMB $MaxDumpMB; send it separately)"); continue }
            if (-not (Test-Path -LiteralPath $dumpOut)) { New-Item -ItemType Directory -Force $dumpOut | Out-Null }
            Copy-Item -LiteralPath $d.FullName -Destination (Join-Path $dumpOut $d.Name) -Force
            $notes.Add("dump    $($d.Name) $mb MB $($d.LastWriteTime.ToString('s'))")
            $taken++
        }
    } else { $notes.Add("missing $DumpDir (Windows crash dumps off or none so far)") }

    # ---------------------------------------------------------------- system info
    $sys = New-Object System.Collections.Generic.List[string]
    $sys.Add("Kamion log bundle $ts")
    $messages = New-Object System.Collections.Generic.List[string]
    $playerLogs = @('Player.log', 'Player-prev.log')
    if ($PSBoundParameters.ContainsKey('LogFile')) {
        $playerLogs += 'Launcher.log'
        $source = if ($LogFile) { Get-Item -LiteralPath $LogFile -Force -ErrorAction SilentlyContinue }
        if ($source -is [IO.FileInfo]) {
            # Use a fixed text extension so the same anonymizer handles any launcher filename.
            [IO.File]::Copy($source.FullName, (Join-Path $logOut 'Launcher.log'))
            $messages.Add("Log sesji: logs/Launcher.log (-logFile), zapis UTC: $($source.LastWriteTimeUtc.ToString('o')).")
        } else {
            $messages.Add('Brak logu sesji (-logFile). Sprawdź podaną ścieżkę i dostęp do pliku. Inne logi nie zastępują tego pliku.')
        }
    }
    if ($NoCrashes) {
        $messages.Add('-NoCrashes pomija zrzuty awarii Windows i całe raporty Unity, w tym tekst raportu Unity.')
    }
    if (-not (Test-Path -LiteralPath (Join-Path $logOut 'Player.log') -PathType Leaf)) {
        $messages.Add('Brak Player.log. Paczka nie zawiera danych z sesji zapisywanych w tym dzienniku.')
        if ($NoCrashes) {
            $messages.Add('Tylko jeśli zgadzasz się dołączyć nieanonimizowane zrzuty (*.dmp), uruchom ponownie Zbierz-logi.cmd bez -NoCrashes. Zrzuty mogą zawierać dane prywatne.')
        } else {
            $messages.Add('Jeśli chcesz ponowić próbę, uruchom grę i po jej zamknięciu ponownie uruchom Zbierz-logi.cmd. Wybierz -NoCrashes, aby pominąć raporty i zrzuty.')
        }
    }
    $sys.AddRange($messages)
    try {
        $os = Get-CimInstance Win32_OperatingSystem
        $sys.Add("OS       $($os.Caption) $($os.Version) build $($os.BuildNumber) $($os.OSArchitecture)")
        $sys.Add(("RAM      {0:N1} GB total, {1:N1} GB free" -f ($os.TotalVisibleMemorySize / 1MB), ($os.FreePhysicalMemory / 1MB)))
    } catch { $sys.Add("OS       unavailable: $($_.Exception.Message)") }
    try {
        Get-CimInstance Win32_Processor | ForEach-Object { $sys.Add("CPU      $($_.Name.Trim()) ($($_.NumberOfCores) cores / $($_.NumberOfLogicalProcessors) threads)") }
    } catch { $sys.Add("CPU      unavailable") }
    try {
        Get-CimInstance Win32_VideoController | ForEach-Object {
            # AdapterRAM is a 32-bit field (caps at 4 GB); the player log [BOOT] line has the real VRAM.
            $sys.Add(("GPU      {0} driver {1} ({2}) AdapterRAM~{3:N1} GB, {4}x{5}" -f $_.Name, $_.DriverVersion, $_.DriverDate,
                ($_.AdapterRAM / 1GB), $_.CurrentHorizontalResolution, $_.CurrentVerticalResolution))
        }
    } catch { $sys.Add("GPU      unavailable") }
    try {
        Get-CimInstance Win32_LogicalDisk -Filter 'DriveType=3' | ForEach-Object {
            $sys.Add(("DISK     {0} {1:N1} GB free of {2:N1} GB" -f $_.DeviceID, ($_.FreeSpace / 1GB), ($_.Size / 1GB)))
        }
    } catch { $sys.Add("DISK     unavailable") }
    $exe = Join-Path $PSScriptRoot 'Kamion.exe'
    $collectorIdentity = $null
    $collectorIdentityNote = 'unknown (build-id.json missing)'
    if (Test-Path -LiteralPath $exe) {
        if (-not $NoCrashes) { $sys.Add("COLLECTOR_DIR   $PSScriptRoot") }
        $sys.Add("COLLECTOR_EXE   SHA256 $((Get-FileHash -Algorithm SHA256 -LiteralPath $exe).Hash.ToLowerInvariant())")
        $buildId = Join-Path $PSScriptRoot 'build-id.json'
        if (Test-Path -LiteralPath $buildId) {
            try {
                $bid = Get-Content -LiteralPath $buildId -Raw | ConvertFrom-Json
                if ($bid.schema -ne 'kamion/build-id/1' -or
                    $bid.contentHash -isnot [string] -or $bid.contentHash -notmatch '^[0-9a-f]{12}\z' -or
                    $bid.gitSha -isnot [string] -or $bid.gitSha -notmatch '^([0-9a-f]{7,40})(?:-dirty)?\z') {
                    throw 'Invalid build-id.json identity'
                }
                $collectorIdentity = "git $($Matches[1].ToLowerInvariant()) content $($bid.contentHash.ToLowerInvariant())"
                $collectorIdentityNote = $collectorIdentity
            } catch { $collectorIdentityNote = 'unknown (build-id.json unreadable or invalid)' }
        }
        $readme = Join-Path $PSScriptRoot 'README.txt'
        if (Test-Path -LiteralPath $readme) { $sys.Add("COLLECTOR_PACKAGE  $((Get-Content -LiteralPath $readme -TotalCount 2)[1])") }
    } else { $collectorIdentityNote = 'unknown (no Kamion.exe next to collect-logs.ps1)' }
    $sys.Add("COLLECTOR_BUILD $collectorIdentityNote")

    foreach ($f in $playerLogs) {
        $identity = Get-PlayerLogIdentity (Join-Path $logOut $f)
        if ($identity.StartsWith('git ')) {
            $relation = 'collector build unknown'
            if ($collectorIdentity) {
                if ($identity -eq $collectorIdentity) { $relation = 'matches collector' }
                else { $relation = 'differs from collector' }
            }
            $identity = "$identity ($relation)"
        }
        $sys.Add("FILE_BUILD logs/$f : $identity")
    }
    # The shared diagnostic and crash directories provide no reliable link to either Player log.
    # List every copied attachment before adding system.txt and dxdiag.txt, which describe the PC.
    Get-ChildItem -LiteralPath $stage -Recurse -File | ForEach-Object {
        $relative = $_.FullName.Substring($stage.Length + 1).Replace('\', '/')
        if ($relative -notin 'logs/Player.log', 'logs/Player-prev.log', 'logs/Launcher.log') {
            $sys.Add("FILE_BUILD ${relative} : unknown (no verified link to a Player log)")
        }
    }
    $sys.Add('')
    $sys.AddRange($notes)
    $sys | Set-Content -LiteralPath (Join-Path $stage 'system.txt') -Encoding UTF8

    if ($DxDiag) {
        $dx = Join-Path $stage 'dxdiag.txt'
        try { Start-Process -FilePath 'dxdiag.exe' -ArgumentList '/t', $dx -Wait -WindowStyle Hidden } catch { "dxdiag failed: $($_.Exception.Message)" | Set-Content $dx }
    }

    # ---------------------------------------------------------------- anonymize text files
    $failureMessage = "Nie udało się zanonimizować logów"
    $names = [ordered]@{ user = $env:USERNAME; pc = $env:COMPUTERNAME }
    $namePatterns = foreach ($label in $names.Keys) {
        $name = $names[$label]
        if ($name -and $name.Length -ge 2) { "(?<${label}>$([regex]::Escape($name)))" }
    }
    if (-not $NoAnonymize -and $namePatterns) {
        # Match complete names in prose and path components. Protect identity fields even
        # when a complete name happens to equal a hash, but still scrub the rest of the line.
        $namePattern = '(?<![\p{L}\p{N}_-])(?:' + ($namePatterns -join '|') + ')(?![\p{L}\p{N}_-])'
        $options = 'IgnoreCase, CultureInvariant, Multiline'
        $reportIdentityPattern = '^(?:(?:COLLECTOR_BUILD|FILE_BUILD logs/(?:Player(?:-prev)?|Launcher)\.log :) git [0-9a-f]{7,40} content [0-9a-f]{12}|COLLECTOR_EXE\s+SHA256 [0-9a-f]{64})(?=\s|$)'
        $replaceName = [Text.RegularExpressions.MatchEvaluator]{
            param($match)
            if ($match.Groups['user'].Success) { return '<user>' }
            if ($match.Groups['pc'].Success) { return '<pc>' }
            return $match.Value
        }
        # Tokenize JSON strings in place to preserve the spelling of numbers, keys and whitespace.
        $jsonString = '"(?:[^"\\]|\\.)*"(?<property>\s*:)?'
        $systemReport = Join-Path $stage 'system.txt'
        $frameTimings = Join-Path $logOut 'diag\frametimes.csv'
        Get-ChildItem -LiteralPath $stage -Recurse -File | Where-Object { $_.Extension -in '.log', '.txt', '.json', '.csv', '.xml' } | ForEach-Object {
            $path = $_.FullName
            if ($path -eq $frameTimings) { return }
            $text = [IO.File]::ReadAllText($path)
            if ($_.Extension -eq '.json') {
                $text = [regex]::Replace($text, $jsonString, [Text.RegularExpressions.MatchEvaluator]{
                    param($match)
                    if ($match.Groups['property'].Success) { return $match.Value }
                    $value = (ConvertFrom-Json -InputObject "{`"value`":$($match.Value)}").value
                    # Some PowerShell versions convert ISO timestamps to DateTime.
                    if ($value -isnot [string]) { return $match.Value }
                    $masked = [regex]::Replace($value, $namePattern, $replaceName, $options)
                    if ($value -ceq $masked) { return $match.Value }
                    return (ConvertTo-Json -InputObject $masked -Compress)
                })
            } else {
                $pattern = "$bootIdentityPattern|$namePattern"
                if ($path -eq $systemReport) { $pattern = "$reportIdentityPattern|$pattern" }
                $text = [regex]::Replace($text, $pattern, $replaceName, $options)
            }
            [IO.File]::WriteAllText($path, $text, (New-Object Text.UTF8Encoding($false)))
        }
    }

    # ---------------------------------------------------------------- zip
    $zip = Join-Path $OutDir "kamion-logi-$ts.zip"
    $failureMessage = "Nie udało się zapisać $zip"
    Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -Force
} catch {
    Write-Host "${failureMessage}: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
} finally {
    try {
        if (Test-Path -LiteralPath $stage) {
            Remove-Item -LiteralPath $stage -Recurse -Force
        }
    } catch {
        Write-Warning "Nie udało się usunąć katalogu roboczego ${stage}: $($_.Exception.Message)"
    }
}

Write-Host "Gotowe: $zip"
foreach ($message in $messages) { Write-Host $message }
if (-not $NoCrashes) { Write-Host 'Uwaga: zrzuty awarii (*.dmp) w paczce mogą zawierać nazwę użytkownika Windows (nie są anonimizowane).' }
Write-Host 'Wyślij ten plik autorowi gry (możesz go najpierw otworzyć i sprawdzić zawartość).'
exit 0
