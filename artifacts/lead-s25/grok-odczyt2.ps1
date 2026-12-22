# Właściciel 22.12: Grok ma mieć pracę non stop do 16:18, także gdy lider nie działa.
# Zadania tylko do odczytu z grok-zapas.txt we WSPÓLNYM worktree (bez commitów), razem z kolejką queue-grok do 18 naraz.
$R='C:\Users\matma\Documents\Claude\kamion'; $L="$R\artifacts\lead-s25"; $wt='C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\grok-przeglad-tekstury-s25'
$end=[datetime]'2026-12-25T00:00:00'; $zap="$L\grok-zapas.txt"; $log="$L\queue-runner.log"
$lim='429|rate.?limit|quota|usage limit|spend cap|insufficient|exceeded|too many requests'
function Write-L($m){ try{ Add-Content $log "$(Get-Date -Format HH:mm:ss) grok-odczyt: $m" }catch{} }
while((Get-Date) -lt [datetime]"2026-12-22T16:21:00"){ Start-Sleep 20 }
$run=@{}; $done=0; $pause=[datetime]::MinValue; $empty=$false; Write-L 'start'
while((Get-Date) -lt $end){
  foreach($n in @($run.Keys)){ if($run[$n].HasExited){
    $o="$R\artifacts\$n"; $code=$run[$n].ExitCode; $run.Remove($n)
    $tail=(Get-Content "$o\cli.log" -Tail 25 -EA Ignore) -join "`n"
    if((-not (Test-Path "$o\WYNIKI.md")) -and $tail -match $lim){ Add-Content $zap $n; $pause=(Get-Date).AddMinutes(10); Set-Content "$o\grok.status" "limit $(Get-Date -Format s)"; Write-L "limit ($n), wraca do zapasu, przerwa 10 min" }
    else { $done++; Set-Content "$o\grok.status" "exit=$code $(Get-Date -Format s)" } } }
  $al=@(Get-Content "$L\alt-grok-jobs.txt" -EA Ignore | Where-Object {$_}); $alt=@($al | Where-Object { (Get-Content "$R\artifacts\$_\cli.status" -Tail 1 -EA Ignore) -like "started*" }).Count; $max=5
  if((Get-Date) -gt $pause -and ($run.Count+$alt) -lt $max){
    $q=@(Get-Content $zap | Where-Object {$_})
    if($q.Count){ $empty=$false; $n=$q[0]; Set-Content $zap ($q | Select-Object -Skip 1); $o="$R\artifacts\$n"
      if((Test-Path "$o\task.md") -and -not (Test-Path "$o\WYNIKI.md")){
        $pre="Pracujesz w folderze $wt, wspólnym dla wielu zleceń TYLKO DO ODCZYTU. Nie zmieniaj w nim żadnych plików, nie używaj git commit, checkout, stash ani reset. Zamiast commitów i STATUS.md zapisuj wyniki na bieżąco wyłącznie w $o\USTALENIA.tsv i $o\WYNIKI.md. Zadanie: $n.`n`n"
        Set-Content "$o\prompt.full.md" ($pre+(Get-Content "$o\task.md" -Raw)+"`n`nPrzypomnienie: bez commitów, zapis tylko w $o.") -Encoding utf8
        Set-Content "$o\run.ps1" "Set-Location '$wt'; `$p=Get-Content '$o\prompt.full.md' -Raw; & 'C:\Users\matma\.grok\bin\grok.exe' -p `$p --cwd '$wt' --always-approve --max-turns 300 *> '$o\cli.log'; exit `$LASTEXITCODE" -Encoding utf8
        $run[$n]=Start-Process pwsh -ArgumentList '-NoProfile','-File',"$o\run.ps1" -WindowStyle Hidden -PassThru
        $null=$run[$n].Handle; Set-Content "$o\grok.status" "started $(Get-Date -Format s) pid=$($run[$n].Id)"; Write-L "start $n (moje $($run.Count), kolejka $alt)" } }
    elseif(-not $empty){ $empty=$true; Write-L 'zapas pusty' } }
  Start-Sleep 12 }
Write-L "koniec, zrobione $done, jeszcze trwa $($run.Count)"
