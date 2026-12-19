#!/bin/bash
# Właściciel 19.12: Codex do północy maks. 2; matmaxalez (codex-2) ma spend cap, czekać do resetu w nocy.
# Od 20.12 00:00 co godzinę test Codex na codex-2; gdy działa → limit 15 i część kolejek alt wraca do Codexa.
cd /c/Users/matma/Documents/Claude/kamion; LOG=artifacts/lead-s25/queue-runner.log
until [ "$(date +%Y%m%d)" -ge 20261220 ]; do sleep 60; done
while true; do
  out=$(cd /c/Users/matma/AppData/Local/Temp && CODEX_HOME='C:\Users\matma\.codex-2' timeout 150 codex exec -m gpt-6.3-astra --skip-git-repo-check "Odpowiedz jednym słowem: ok" 2>&1)
  if echo "$out" | grep -qx 'ok' && ! echo "$out" | grep -qi 'spend cap'; then
    echo 15 > artifacts/lead-s25/max.txt
    for q in grok mistral helium; do f=artifacts/lead-s25/queue-$q.txt; n=$(( $(wc -l < $f) / 2 )); [ $n -gt 0 ] && { tail -n $n $f >> artifacts/lead-s25/queue.txt; head -n -$n $f > /tmp/ms && cat /tmp/ms > $f; }; done
    echo "$(date +%T) max-switch: Codex (codex-2) działa po resecie, limit 15, połowa kolejek alt wróciła do Codexa" >> $LOG; exit 0
  fi
  echo "$(date +%T) max-switch: Codex nadal spend cap, test za 1 h" >> $LOG; sleep 3600
done
