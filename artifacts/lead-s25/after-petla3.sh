#!/bin/bash
# Po wyjściu codex-petla-odbior3 i codex-ktl-q9-wydajnosc dokłada codex-zapis-kursu-unity-s25.
cd /c/Users/matma/Documents/Claude/kamion/artifacts/lead-s25
while tail -qn1 ../codex-petla-odbior3-s25/cli.status ../codex-ktl-q9-wydajnosc-s25/cli.status | grep -q ^started; do sleep 30; done
grep -qx codex-zapis-kursu-unity-s25 queue.txt || echo codex-zapis-kursu-unity-s25 >> queue.txt
echo "$(date +%T) after-petla3: zapis-kursu-unity dodane" >> queue-runner.log
