#!/bin/bash
# Kolejka dla modeli poza Codexem: Grok, Mistral, Antigravity Helium (właściciel 19.12: do 5 naraz, bez limitu).
# TOOL=grok|mistral|neon, QNAME=nazwa kolejki (queue-$QNAME.txt), MODEL=opcjonalny model, MAXALT=ile naraz.
# Gdy zlecenie padnie na limicie (429/quota/limit/spend cap): zlecenie wraca do kolejki, kolejka pauzuje.
# Co godzinę test jednym promptem; po 24 h bez sukcesu dalej próbuje raz na dobę. Nigdy nie kończy pracy na stałe.
cd /c/Users/matma/Documents/Claude/kamion
TOOL=${TOOL:-grok}; QNAME=${QNAME:-$TOOL}; MAXALT=${MAXALT:-5}
Q=artifacts/lead-s25/queue-$QNAME.txt; LOG=artifacts/lead-s25/queue-runner.log
MINE=artifacts/lead-s25/alt-$QNAME$ACCT-jobs.txt; PAUSE=artifacts/lead-s25/pause-$QNAME$ACCT.txt; touch $Q $MINE
# ACCT=2: drugie konto Antigravity (samsufidev, token w pliku w ~/.gemini-2); z ONLYWHEN=<plik pauzy konta 1> działa tylko podczas jego pauzy
[ "$ACCT" = 2 ] && export AGY_CLI_FORCE_FILE_TOKEN_STORAGE=1 ANTIGRAVITY_GEMINI_DIR='C:\Users\matma\.gemini-2'
LIMRE='429|rate.?limit|quota|usage limit|spend cap|insufficient|exceeded|too many requests|credit'
probe() { cd "C:/Users/matma/AppData/Local/Temp"; case $TOOL in
  grok) out=$(timeout 120 /c/Users/matma/.grok/bin/grok.exe -p "Odpowiedz jednym słowem: ok" 2>&1);;
  mistral) out=$(timeout 120 /c/Users/matma/.local/bin/vibe.exe -p "Odpowiedz jednym słowem: ok" --max-turns 1 2>&1);;
  neon) out=$(timeout 120 /c/Users/matma/AppData/Local/agy/bin/agy.exe -p "Odpowiedz jednym słowem: ok" --model ${MODEL:-gemini-helium-high} 2>&1);;
  esac; cd /c/Users/matma/Documents/Claude/kamion; echo "$out" | grep -qi '^ok' ; }
# Użycie konta (grok usage, agy usage; Mistral nie ma takiej komendy — tylko test promptem)
usage() { case $TOOL in grok) timeout 60 /c/Users/matma/.grok/bin/grok.exe usage 2>&1 | tr '\n' ' ';;
  neon) timeout 60 /c/Users/matma/AppData/Local/agy/bin/agy.exe usage 2>&1 | grep -i gemini | tr '\t\n' '  ';; *) echo "brak komendy usage";; esac; }
limit_n() { if [ $(date +%s) -lt $(date -d "2026-12-22 16:10" +%s) ]; then echo 18; else echo 5; fi; }
running() { wc -l < $MINE; }
while true; do
  # zlecenia zakończone: limit → z powrotem do kolejki i pauza
  for x in $(cat $MINE); do s=$(tail -n1 artifacts/$x/cli.status 2>/dev/null); case "$s" in started*|"") continue;; esac
    sed -i "/^$x\$/d" $MINE
    if ! echo "$s" | grep -q '^exit=0' && tail -c 4000 artifacts/$x/cli.log 2>/dev/null | grep -qiE "$LIMRE"; then
      echo $x >> $Q; [ -f $PAUSE ] || { date +%s > $PAUSE; echo "$(date +%T) alt-$QNAME: limit ($x), pauza, zlecenie wraca do kolejki. Użycie: $(usage)" >> $LOG; }
    fi; done
  if [ -f $PAUSE ]; then since=$(( $(date +%s) - $(cat $PAUSE) )); wait_s=3600; [ $since -gt 86400 ] && wait_s=86400
    last=$(stat -c %Y $PAUSE); if [ $(( $(date +%s) - last )) -ge $wait_s ]; then
      if probe; then rm -f $PAUSE; echo "$(date +%T) alt-$QNAME: limit minął, wznawiam" >> $LOG; else touch $PAUSE; echo "$(date +%T) alt-$QNAME: nadal limit, kolejna próba za $((wait_s/3600)) h. Użycie: $(usage)" >> $LOG; fi
    fi; sleep 60; continue; fi
  [ -n "$ONLYWHEN" ] && [ ! -f "$ONLYWHEN" ] && { sleep 60; continue; }
  [ -s $Q ] || { sleep 60; continue; }
  [ "$(running)" -ge "$(limit_n)" ] && { sleep 30; continue; }
  x=$(head -1 $Q); sed -i 1d $Q; [ -z "$x" ] && continue
  case $x in tile-*) t=0; for m in artifacts/lead-s25/alt-*-jobs.txt; do for y in $(grep "^tile-" $m); do tail -n1 artifacts/$y/cli.status 2>/dev/null | grep -q "^exit" || t=$((t+1)); done; done; if [ $t -ge ${MAXTILES:-10} ]; then echo $x >> $Q; sleep 60; continue; fi;; esac
  echo $x >> $MINE
  ( echo "$(date +%T) $(pwsh -NoProfile -File scripts/cli-jobs/start-job.ps1 -Name $x -Tool $TOOL ${MODEL:+-Model $MODEL} -MaxPrice 50 -TimeLimit 7200 2>&1 | tail -1) (alt-$QNAME)" >> $LOG ) &
  sleep 35
done
