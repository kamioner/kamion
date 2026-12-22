# Dopóki codex-ktl-q9-wydajnosc-s25 trwa: gdy jego pomiar czeka na CPU, a żadne Unity nie pracuje, otwiera okno ciszy (maks. 5 okien, przerwa 10 min).
$R='C:\Users\matma\Documents\Claude\kamion\artifacts'; $s="$R\lead-s25\quiet-window.ps1"; $log="$R\lead-s25\quiet-window.log"; $n=0
while($n -lt 5 -and (Get-Content "$R\codex-ktl-q9-wydajnosc-s25\cli.status" -Tail 1) -like 'started*'){
  Start-Sleep 20
  $all=Get-CimInstance Win32_Process
  $wait=$all | Where-Object { $_.Name -eq 'pwsh.exe' -and $_.CommandLine -match 'measure\.ps1|quiet\.ps1' }
  if(-not $wait -or ($all | Where-Object Name -in 'Unity.exe','Kamion.exe')){ continue }
  $csv=Get-ChildItem "$R\codex-ktl-q9-wydajnosc-s25\*\cpu.csv" | Sort-Object LastWriteTime -Descending | Select-Object -First 1
  $t=@(Get-Content $csv -Tail 15); if($t.Count -lt 15 -or ($t | Where-Object { $_ -notmatch ',before,' })){ continue }
  $ids=@(($all | Where-Object { $_.Name -eq 'python.exe' -and $_.CommandLine -match 'build_world|inspect_tile|artifacts[/\\]codex-(?!ktl-q9)[\w-]+-s25[/\\][^"]*\.py' }).ProcessId)
  if(-not $ids){ continue }
  $j=$ids -join ','; $n++; Add-Content $log "$(Get-Date -Format 'HH:mm:ss') auto: okno $n dla $j"
  Start-Process pwsh -WindowStyle Hidden -ArgumentList '-NoProfile','-Command',"& '$s' -Ids $j -Minutes 14 -ResumeOnly"
  Start-Process pwsh -WindowStyle Hidden -Wait -ArgumentList '-NoProfile','-Command',"& '$s' -Ids $j -Minutes 12"
  Start-Sleep 600 }
Add-Content $log "$(Get-Date -Format 'HH:mm:ss') auto: koniec"
