#!/bin/bash
# Kolejka dla Groka i Mistrala (właściciel 19.12: korzystaj bez limitu). TOOL=grok|mistral, MAXALT=ile naraz.
cd /c/Users/matma/Documents/Claude/kamion
TOOL=${TOOL:-grok}; MAXALT=${MAXALT:-4}; Q=artifacts/lead-s25/queue-${QNAME:-$TOOL}.txt; LOG=artifacts/lead-s25/queue-runner.log; touch $Q
running() { n=0; for f in $(find artifacts -maxdepth 2 -name cli.status -newermt "-2 days" 2>/dev/null); do tail -n1 "$f" | grep -q "^started .* tool=$TOOL " && n=$((n+1)); done; echo $n; }
while true; do
  [ -s $Q ] || { sleep 60; continue; }
  [ "$(running)" -ge "$MAXALT" ] && { sleep 30; continue; }
  x=$(head -1 $Q); sed -i 1d $Q; [ -z "$x" ] && continue
  echo "$(date +%T) $(pwsh -NoProfile -File scripts/cli-jobs/start-job.ps1 -Name $x -Tool $TOOL ${MODEL:+-Model $MODEL} -MaxPrice 50 -TimeLimit 7200 2>&1 | tail -1) (alt)" >> $LOG
  sleep 20
done
