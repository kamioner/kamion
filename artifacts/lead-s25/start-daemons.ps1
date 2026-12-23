# Uruchamia brakujące automaty lidera jako osobne procesy Windows. Działających nie rusza.
$b = "C:\Program Files\Git\bin\bash.exe"; $r = "/c/Users/matma/Documents/Claude/kamion"
$d = @(
 @("r5","queue-runner5.sh","PAR=3 MAX=5"),
 @("mistral","runner-alt.sh","TOOL=mistral QNAME=mistral MAXALT=5 MAXTILES=8"),
 @("helium","runner-alt.sh","TOOL=neon QNAME=helium MODEL=gemini-helium-high MAXALT=6 MAXTILES=8"),
 @("opus","runner-alt.sh","TOOL=neon QNAME=opus MODEL=claude-opus-5-5-medium MAXALT=1 MAXTILES=1"),
 @("grok","runner-grok.sh","TOOL=grok QNAME=grok MAXALT=5 MAXTILES=8"),
 @("automerge","auto-merge.sh",""), @("diskguard","disk-guard.sh",""), @("hddguard","hdd-guard.sh",""),
 @("failwt","failwt-requeue.sh",""), @("spendcap","spendcap-requeue.sh",""), @("orphan","orphan-requeue.sh",""), @("heliumreset","helium-po-resecie.sh","")
)
$run = (Get-CimInstance Win32_Process -Filter "Name='bash.exe'").CommandLine -join "`n"
foreach ($x in $d) {
  if ($run -match [regex]::Escape("daemon-$($x[0]).out")) { "$($x[0]): działa"; continue }
  Start-Process $b -ArgumentList "-lc","`"cd $r && $($x[2]) bash artifacts/lead-s25/$($x[1]) >> artifacts/lead-s25/daemon-$($x[0]).out 2>&1`"" -WindowStyle Hidden
  "$($x[0]): uruchomiony"
}
