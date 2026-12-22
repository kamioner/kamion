# Okno ciszy: wstrzymuje wskazane procesy python (tylko build_world/inspect_tile), wznawia po pomiarze albo po limicie minut.
param([int[]]$Ids,[int]$Minutes=12,[switch]$ResumeOnly)
Add-Type -Name N -Namespace W -MemberDefinition '[DllImport("ntdll.dll")] public static extern int NtSuspendProcess(IntPtr h);[DllImport("ntdll.dll")] public static extern int NtResumeProcess(IntPtr h);'
$log='C:\Users\matma\Documents\Claude\kamion\artifacts\lead-s25\quiet-window.log'
function Write-Q($m){ Add-Content $log "$(Get-Date -Format 'HH:mm:ss') $m" }
function Get-Target { foreach($i in $Ids){ $c=Get-CimInstance Win32_Process -Filter "ProcessId=$i" -EA Ignore; if($c -and $c.Name -eq 'python.exe' -and $c.CommandLine -match 'build_world|inspect_tile|artifacts[/\\]codex-(?!ktl-q9)[\w-]+-s25[/\\][^"]*\.py'){ Get-Process -Id $i -EA Ignore } } }
if($ResumeOnly){ Start-Sleep ($Minutes*60); foreach($p in Get-Target){ if(($p.Threads|Where-Object{$_.ThreadState -eq 'Wait' -and $_.WaitReason -eq 'Suspended'})){ $r=[W.N]::NtResumeProcess($p.Handle); Write-Q "straznik wznowil $($p.Id) rc=$r" } }; exit }
$t=@(Get-Target)
try { foreach($p in $t){ $r=[W.N]::NtSuspendProcess($p.Handle); Write-Q "pauza $($p.Id) rc=$r" }
  $end=(Get-Date).AddMinutes($Minutes)
  while((Get-Date) -lt $end){ Start-Sleep 10; if(-not (Get-CimInstance Win32_Process -Filter "Name='pwsh.exe'" | Where-Object { $_.CommandLine -match 'measure\.ps1|quiet\.ps1' })){ Write-Q 'pomiar zakonczony'; break } }
} finally { foreach($p in $t){ $r=[W.N]::NtResumeProcess($p.Handle); Write-Q "wznowiono $($p.Id) rc=$r" } }
