# Wymienia tylko automat kolejki Grok; zleceń nie rusza.
$p = Get-CimInstance Win32_Process -Filter "Name='bash.exe'"
$root = @($p | Where-Object { $_.CommandLine -match 'daemon-grok\.out' -or $_.CommandLine -match 'QNAME=grok' }).ProcessId
$ids = [Collections.Generic.HashSet[int]]::new(); foreach($r in $root){ [void]$ids.Add($r) }
do { $n=$ids.Count; foreach($q in $p){ if($ids.Contains([int]$q.ParentProcessId)){ [void]$ids.Add([int]$q.ProcessId) } } } while($ids.Count -ne $n)
"stare procesy: $($ids -join ',')"
foreach($i in $ids){ Stop-Process -Id $i -Force -EA Ignore }
Start-Sleep 2; & "$PSScriptRoot\start-daemons.ps1" | Select-String grok
