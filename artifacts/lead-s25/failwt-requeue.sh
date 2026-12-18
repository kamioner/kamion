#!/bin/bash
# Co 20 min: zlecenia z "FAIL wt" (brak cli.status) → usuń scaloną starą gałąź i dopisz ponownie do queue.txt (bez duplikatów).
cd /c/Users/matma/Documents/Claude/kamion; Q=artifacts/lead-s25/queue.txt; LOG=artifacts/lead-s25/queue-runner.log
while true; do
  for x in $(grep 'FAIL.* wt ' $LOG | tail -60 | awk '{print $NF}' | sort -u); do
    [ -f artifacts/$x/cli.status ] && continue; [ -f artifacts/$x/task.md ] || continue
    if git show-ref -q refs/heads/$x; then git merge-base --is-ancestor $x HEAD && git branch -D -q $x || continue; fi
    grep -qx $x $Q || { echo $x >> $Q; echo "$(date +%T) failwt-requeue: $x" >> $LOG; }
  done; sleep 1200; done
