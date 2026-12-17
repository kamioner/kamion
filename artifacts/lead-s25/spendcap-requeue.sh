#!/bin/bash
# Co 5 min: zlecenia zakończone błędem spend cap na koncie domyślnym (ula) wznawia przez kolejkę (start-job używa codex-2 z codex-home.txt).
cd /c/Users/matma/Documents/Claude/kamion; LOG=artifacts/lead-s25/queue-runner.log
while true; do
  for s in $(find artifacts -maxdepth 2 -name cli.status -newermt "2026-12-16 02:00"); do d=$(dirname $s); x=$(basename $d)
    tail -n1 $s | grep -q '^exit=0' && continue; tail -n1 $s | grep -q '^started' && continue
    [ -f $d/.requeued-spendcap ] && continue
    tail -c 3000 $d/cli.log 2>/dev/null | grep -qiE 'spend cap|usage limit|hit your|rate limit|limit reached' || continue
    printf '\n## Lider (auto) — wznowienie po limicie wydatków konta\nDokończ od stanu gałęzi (commity WIP zachowane).\n' >> $d/task.md
    touch $d/.requeued-spendcap; grep -qx "$x" artifacts/lead-s25/queue.txt || echo $x >> artifacts/lead-s25/queue.txt
    echo "$(date +%T) spendcap-requeue: $x → codex-2" >> $LOG
  done; sleep 300; done
