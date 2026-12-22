#!/bin/bash
# Co godzinę jednym słowem sprawdza oba konta Codex; gdy któreś działa, ustawia codex-home.txt, dokłada odłożone zlecenia i kończy.
cd /c/Users/matma/Documents/Claude/kamion; L=artifacts/lead-s25; P=$L/queue-po-limicie-codex.txt
while [ -s $P ]; do
  for h in .codex .codex-2; do
    o=$(cd /tmp && CODEX_HOME="C:/Users/matma/$h" timeout 90 codex exec -m gpt-6.2-sol --skip-git-repo-check "ok" </dev/null 2>&1); rc=$?
    [ $rc = 0 ] && ! echo "$o" | grep -qiE 'spend cap|usage limit|ERROR' || continue
    printf '%s' "C:\\Users\\matma\\$h" > $L/codex-home.txt
    while read -r x; do [ -n "$x" ] || continue; tail -n1 artifacts/$x/cli.status 2>/dev/null | grep -qE '^(exit=0|started)' && continue
      rm -f artifacts/$x/.requeued-spendcap; grep -qx "$x" $L/queue.txt || echo $x >> $L/queue.txt; done < $P
    : > $P; echo "$(date +%T) codex-probe: konto $h działa, zlecenia wznowione" >> $L/queue-runner.log; exit; done
  sleep 3600; done
