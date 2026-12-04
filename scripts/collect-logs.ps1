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
  Privacy: the Windows user name and the computer name are replaced by <user> / <pc> in every text file;
  nothing is uploaded anywhere — the tester sends the zip manually. Crash dumps (*.dmp) are binary and are NOT
  anonymized (they can contain the Windows user name in paths). -NoCrashes keeps recognized text
  from Unity crash reports and diag, omits binary attachments and WER dumps, and records omissions in system.txt.
  system.txt identifies the collector package separately from each Player log's own [BOOT] build identity (ADR 0276).
.EXAMPLE
  powershell -NoProfile -ExecutionPolicy Bypass -File collect-logs.ps1
  powershell -NoProfile -ExecutionPolicy Bypass -File collect-logs.ps1 -DxDiag -OutDir D:\
.NOTES
  Exit 0 = zip written (even if no log exists yet: then system.txt says so); 1 = could not write the zip.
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
    [switch]$NoAnonymize
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2

$ts = Get-Date -Format 'yyyyMMdd-HHmmss'
if (-not $OutDir) { $OutDir = [Environment]::GetFolderPath('Desktop') }
if (-not (Test-Path $OutDir)) { $OutDir = $env:TEMP }
$stage = Join-Path $env:TEMP "kamion-logs-$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory $stage | Out-Null

$logDir = Join-Path $env:USERPROFILE "AppData\LocalLow\$Company\$Product"
$crashDir = Join-Path $env:TEMP "$Company\$Product\Crashes"
$notes = New-Object System.Collections.Generic.List[string]
$textExtensions = '.log', '.txt', '.json', '.csv', '.xml'

function Copy-IfExists([string]$src, [string]$dst) {
    if (Test-Path -LiteralPath $src) {
        Copy-Item -LiteralPath $src -Destination $dst -Recurse -Force
        $notes.Add("copied  $src")
        return $true
    }
    $notes.Add("missing $src")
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
            if ($line -notmatch '^\[BOOT\] Kamion \S+ \(([0-9a-f]{7,40})(?:-dirty)?\) content=([0-9a-f]{12})(?:\s|$)') {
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

function Copy-TextTree([string]$src, [string]$dst) {
    $src = (Get-Item -LiteralPath $src).FullName
    $count = 0
    foreach ($file in Get-ChildItem -LiteralPath $src -Recurse -File) {
        $relative = $file.FullName.Substring($src.Length + 1)
        if ($file.Extension -notin $textExtensions) {
            $notes.Add("omitted $src\$relative (-NoCrashes)")
            continue
        }
        $target = Join-Path $dst $relative
        [void][IO.Directory]::CreateDirectory((Split-Path -Parent $target))
        Copy-Item -LiteralPath $file.FullName -Destination $target -Force
        $count++
    }
    return $count
}

# ---------------------------------------------------------------- logs
$logOut = Join-Path $stage 'logs'
New-Item -ItemType Directory -Force $logOut | Out-Null
foreach ($f in 'Player.log', 'Player-prev.log') { [void](Copy-IfExists (Join-Path $logDir $f) (Join-Path $logOut $f)) }
$diag = Join-Path $logDir 'diag'
if ($NoCrashes) {
    if (Test-Path -LiteralPath $diag -PathType Container) {
        $count = Copy-TextTree $diag (Join-Path $logOut 'diag')
        $notes.Add("diag    $diag ($count text files collected)")
    } else { $notes.Add("missing $diag (diagnostics directory)") }
} else {
    [void](Copy-IfExists $diag (Join-Path $logOut 'diag'))
}

# ---------------------------------------------------------------- crash reports (newest first)
if (Test-Path -LiteralPath $crashDir -PathType Container) {
    $crashOut = Join-Path $stage 'crashes'
    $reports = @(Get-ChildItem -LiteralPath $crashDir -Directory |
        Sort-Object LastWriteTime -Descending | Select-Object -First $MaxCrashes)
    if ($reports.Count -eq 0) { $notes.Add("none    $crashDir (no crash report selected)") }
    foreach ($report in $reports) {
        $target = Join-Path $crashOut $report.Name
        if ($NoCrashes) {
            $count = Copy-TextTree $report.FullName $target
            if ($count -gt 0) { $notes.Add("crash   $($report.Name) (text report collected: $count files)") }
            else { $notes.Add("crash   $($report.Name) (no text report)") }
        } else {
            [void][IO.Directory]::CreateDirectory($crashOut)
            Copy-Item -LiteralPath $report.FullName -Destination $target -Recurse -Force
            $notes.Add("crash   $($report.Name)")
        }
    }
} else { $notes.Add("missing $crashDir (no crash so far)") }

# ---------------------------------------------------------------- Windows crash dumps (WER LocalDumps, newest first)
# JAK-GRAC-PC: the D3D12 crash of 16.11 left only %LOCALAPPDATA%\CrashDumps\Kamion.exe.<pid>.dmp. WER writes there only
# when LocalDumps is enabled (Microsoft: off by default). Same privacy rule as above: binary, not anonymized.
if (-not $DumpDir) { $DumpDir = Join-Path $env:LOCALAPPDATA 'CrashDumps' }
if (Test-Path -LiteralPath $DumpDir -PathType Container) {
    $dumps = @(Get-ChildItem -LiteralPath $DumpDir -File -Filter 'Kamion*.dmp' | Sort-Object LastWriteTime -Descending)
    if ($dumps.Count -eq 0) { $notes.Add("none    $DumpDir\Kamion*.dmp") }
    $dumpOut = Join-Path $stage 'crashdumps'
    $taken = 0
    foreach ($d in $dumps) {
        if ($NoCrashes) { $notes.Add("dump omitted $($d.Name) (-NoCrashes)"); continue }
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
    $sys.Add("COLLECTOR_DIR   $PSScriptRoot")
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

foreach ($f in 'Player.log', 'Player-prev.log') {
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
    if ($relative -notin 'logs/Player.log', 'logs/Player-prev.log') {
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
if (-not $NoAnonymize) {
    $pairs = @(@(@($env:USERNAME, '<user>'), @($env:COMPUTERNAME, '<pc>')) | Where-Object { $_[0] -and $_[0].Length -ge 2 })
    Get-ChildItem -LiteralPath $stage -Recurse -File | Where-Object { $_.Extension -in $textExtensions } | ForEach-Object {
        $text = [IO.File]::ReadAllText($_.FullName)
        foreach ($p in $pairs) { $text = [regex]::Replace($text, [regex]::Escape($p[0]), $p[1], 'IgnoreCase') }
        [IO.File]::WriteAllText($_.FullName, $text, (New-Object Text.UTF8Encoding($false)))
    }
}

# ---------------------------------------------------------------- zip
$zip = Join-Path $OutDir "kamion-logi-$ts.zip"
try {
    Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -Force
} catch {
    Write-Host "Nie udało się zapisać $zip : $($_.Exception.Message)" -ForegroundColor Red
    exit 1
} finally { Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction SilentlyContinue }
Write-Host "Gotowe: $zip"
if (-not $NoCrashes) { Write-Host 'Uwaga: zrzuty awarii (*.dmp) w paczce mogą zawierać nazwę użytkownika Windows (nie są anonimizowane).' }
Write-Host 'Wyślij ten plik autorowi gry (możesz go najpierw otworzyć i sprawdzić zawartość).'
exit 0
