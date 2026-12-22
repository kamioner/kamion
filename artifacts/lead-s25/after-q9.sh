#!/bin/bash
# Po wyjściu codex-ktl-q9-wydajnosc-s25 dokłada odłożone zlecenia; lekkie najpóźniej 09:15.
cd /c/Users/matma/Documents/Claude/kamion/artifacts/lead-s25
add(){ grep -qx "$1" $2 || echo "$1" >> $2; }
light=0
lekkie(){ [ $light = 1 ] && return; add helium-terrain-lod1-s25 queue-helium.txt; add mistral-checklista-aktualizacja-s25 queue-mistral.txt; add grok-sterownik-ronda-s25 queue-grok.txt; light=1; echo "$(date +%T) after-q9: lekkie dodane" >> queue-runner.log; }
while tail -n1 ../codex-ktl-q9-wydajnosc-s25/cli.status | grep -q ^started; do [ $(date +%H%M) -ge 0915 ] && lekkie; sleep 30; done
lekkie; rm -f ../codex-gis-testy-s25/.requeued-spendcap
add codex-siatki-pomiar-s25 queue.txt; add codex-gis-testy-s25 queue.txt
echo "$(date +%T) after-q9: ciezkie dodane" >> queue-runner.log
