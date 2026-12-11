# B-240 · status

- Baza `e1d6727bf5c7a0696c1910961d8c3e46c8db4da7` z lokalnego `main`. Próba regresji na kodzie bazowym dała 6 niepowodzeń i 4 zaliczenia (`pytest-przed.log`). Krótki dojazd przy `trim=3,5 m` dał znak 0,5 m za wjazdem. W zwykłym dojeździe raport podał 15,0 m przy zmierzonych 14,5 m od wejścia.
- Następna komenda po korekcie `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_limit_signs_0307.py`.

- Poprawka `limit_signs.py` weryfikuje przyciętą stację względem granicy z grafu w kierunku jazdy. `pytest-po.log` potwierdza 87 zaliczonych testów z czterema bramkami. `delta.log` potwierdza identyczne instancje dla zwykłego dojazdu i próby z grafem Tykocina.
- Następna komenda pod slotem heavy `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter NavRestriction0307Tests`.
