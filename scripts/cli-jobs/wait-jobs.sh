#!/usr/bin/env bash
# s25: czeka, aż którekolwiek z podanych zleceń skończy (cli.status exit=), wypisuje je.
cd /c/Users/matma/Documents/Claude/kamion
while true; do
  for n in "$@"; do
    if grep -q '^exit=' artifacts/$n/cli.status 2>/dev/null && [ ! -f artifacts/$n/.seen ]; then
      touch artifacts/$n/.seen; echo "DONE $n $(cat artifacts/$n/cli.status)"; grep -c "spend cap" artifacts/$n/cli.log; exit 0
    fi
  done
  sleep 60
done
