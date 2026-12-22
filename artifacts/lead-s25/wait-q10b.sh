#!/bin/bash
# Dokłada odbiór q10, gdy woda, las i poprawki wsi mają exit=0 i są w main oraz skończył się pomiar q9.
cd /c/Users/matma/Documents/Claude/kamion; L=artifacts/lead-s25; Z=codex-ktl-q10-odbior-s25
while ! [ -e artifacts/$Z/cli.status ]; do ok=1
  for x in helium-ktl-q10-05-s25 grok-ktl-q10-06-s25 helium-q10-04-poprawki-s25 codex-ktl-q9-wydajnosc-s25; do
    tail -n1 artifacts/$x/cli.status 2>/dev/null | grep -q '^exit=0' || ok=0
    b=$(git rev-parse -q --verify refs/heads/$x); [ -z "$b" ] || git merge-base --is-ancestor $b main || ok=0; done
  [ $ok = 1 ] && { grep -qx $Z $L/queue.txt || echo $Z >> $L/queue.txt; echo "$(date +%T) wait-q10b: odbiór q10 w kolejce" >> $L/queue-runner.log; exit; }
  sleep 180; done
