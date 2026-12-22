#!/bin/bash
# Automat scalania (właściciel 16.12: gdy lider Claude nie działa). Co 30 min: zlecenia exit=0 z WYNIKI.md → merge --no-ff (STATUS.md ours, LICENSES/README unia, inny konflikt → pomiń), push na kamioner.
cd /c/Users/matma/Documents/Claude/kamion; LOG=artifacts/lead-s25/queue-runner.log
while true; do
  L=""; for f in $(find artifacts -maxdepth 2 -name cli.status -newermt "2026-12-16 00:00"); do d=$(dirname $f); x=$(basename $d)
    git show-ref -q refs/heads/$x || continue; grep -qx "$x" artifacts/lead-s25/merge-skip.txt 2>/dev/null && continue; tail -n1 $f | grep -q '^exit=0' || continue
    git merge-base --is-ancestor $x HEAD && continue
    { [ -f $d/WYNIKI.md ] || git diff --name-only main...$x | grep -qi wyniki; } || continue
    # raport zakazuje scalania -> wstrzymaj dla lidera
    { cat $d/WYNIKI.md 2>/dev/null || git show $x:artifacts/$x/WYNIKI.md 2>/dev/null; } | grep -v "^$" | head -14 | grep -qiE "porzuci|nie scala(ć|Ć|c)([^a-zł]|$)|nie włącza(ć|Ć)" && { echo $x >> artifacts/lead-s25/merge-skip.txt; echo "$(date +%T) auto-merge: WSTRZYMANO $x (raport zakazuje scalania)" >> $LOG; continue; }
    L="$L $x"; done
  if [ -n "$L" ]; then git status --short | grep -q '^ M STATUS.md' && git checkout -- STATUS.md
    bash artifacts/lead-s25/merge.sh $L > /tmp/automerge.out 2>&1
    n=$(wc -w < /tmp/merged.txt); ab=$(grep -c ABORT /tmp/automerge.out)
    echo "- **$(date '+%d.%m %H:%M') (auto-merge)** scalono $n, pominięto $ab (konflikty)." > /tmp/k.txt; sed -i '531r /tmp/k.txt' HANDOVER.md; git add HANDOVER.md; git commit -q -m "HANDOVER auto-merge" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
    git push -q kamioner main >/dev/null 2>&1
    for m in $(cat /tmp/merged.txt); do case $m in tile-podlaskie-*|*-prep*) continue;; esac; timeout 600 pwsh -NoProfile -File scripts/cli-jobs/rmwt.ps1 -Names $m >/dev/null 2>&1; git branch -D -q $m 2>/dev/null; done; git worktree prune
    echo "$(date +%T) auto-merge: $n scalonych, $ab konfliktów" >> $LOG; fi
  sleep 900; done
