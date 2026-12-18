#!/bin/bash
# Co 10 min: worktree *-s25 bez cli.status, nie w kolejce i niezakładany teraz -> dopisz do kolejki (po restarcie runnera).
cd /c/Users/matma/Documents/Claude/kamion; Q=artifacts/lead-s25/queue.txt; LOG=artifacts/lead-s25/queue-runner.log
while true; do
  busy=$(pwsh -NoProfile -c "(Get-CimInstance Win32_Process | Where-Object { \$_.CommandLine -match 'new-agent-worktree.ps1 -Name|start-job.ps1 -Name' }).CommandLine -join ' '")
  for b in $(git worktree list | awk '{print $NF}' | tr -d '[]' | grep -- '-s25$'); do
    case $b in build12-s25|build*|win-build*|regen-*|agent-*) continue;; esac
    [ -f artifacts/$b/cli.status ] && continue; [ -f artifacts/$b/task.md ] || continue
    grep -qx "$b" $Q && continue; case "$busy" in *"$b"*) continue;; esac
    echo $b >> $Q; echo "$(date +%T) orphan-requeue: $b" >> $LOG
  done; sleep 600
done
