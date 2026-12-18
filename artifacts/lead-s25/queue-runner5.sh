#!/bin/bash
# Następca runner3 (17.12): worktree zakładane RÓWNOLEGLE (do PAR naraz) w tle, rotacja dysków C/D/E wg wolnego miejsca.
cd /c/Users/matma/Documents/Claude/kamion
MAX=${MAX:-45}; PAR=${PAR:-6}; MODEL=${MODEL:-gpt-6.3-astra}; Q=artifacts/lead-s25/queue.txt; LOG=artifacts/lead-s25/queue-runner.log
running() { n=0; for f in $(find artifacts -maxdepth 2 -name cli.status -newermt "-2 days" 2>/dev/null); do case "$(tail -n 1 "$f")" in started*) n=$((n+1));; esac; done; echo $n; }
pickdrive() { pwsh -NoProfile -c '$d=@("C","D","E") | ForEach-Object { [pscustomobject]@{N=$_;F=(Get-PSDrive $_).Free} } | Sort-Object F -Descending; if($d[0].F -lt 40GB){ "WAIT" } elseif(@($d | Where-Object { $_.F -gt 60GB }).Count -ge 2){ $d[(Get-Random -Maximum 2)].N } else { $d[0].N }'; }
launch() { x=$1
  dr=$(pickdrive); if [ "$dr" = WAIT ]; then echo $x >> $Q; echo "$(date +%T) r5: dyski < 40 GB, czekam" >> $LOG; sleep 300; return; fi
  if ! git worktree list | grep -q "\[$x\]"; then
    pwsh -NoProfile -File scripts/new-agent-worktree.ps1 -Name $x -Base main -NoLibrary -Drive $dr >/dev/null 2>&1 || { echo "$(date +%T) FAIL wt $x" >> $LOG; return; }
  elif [ -f artifacts/$x/cli.log ]; then
    cp artifacts/$x/cli.log artifacts/$x/cli-try$(date +%H%M).log
    printf '\n## Wznowienie (lider)\nPoprzednie uruchomienie zostało przerwane. Kontynuuj od commitów WIP na tej gałęzi; najpierw `git merge main`. Dokończ zadanie, testy, WYNIKI.md i commit końcowy.\n' >> artifacts/$x/task.md
  fi
  echo "$(date +%T) $(pwsh -NoProfile -File scripts/cli-jobs/start-job.ps1 -Name $x -Tool codex -Model $MODEL 2>&1 | tail -1) (r5)" >> $LOG
}
while true; do
  if [ ! -s $Q ]; then sleep 60; continue; fi
  if [ "$(jobs -rp | wc -l)" -ge "$PAR" ]; then sleep 5; continue; fi
  r=$(running); if [ $((r + $(jobs -rp | wc -l))) -ge "$MAX" ]; then sleep 30; continue; fi
  x=$(head -1 $Q); sed -i 1d $Q; [ -z "$x" ] && continue
  case $x in tile-podlaskie-*) t=0; for f in $(find artifacts -maxdepth 2 -path "*tile-podlaskie-*" -name cli.status -newermt "-2 days"); do tail -n1 $f | grep -q "^started" && t=$((t+1)); done; if [ $t -ge ${TILES:-12} ]; then echo $x >> $Q; sleep 20; continue; fi;; esac
  launch $x & sleep 2
done
