# B-240 · status

- Baza `e1d6727bf5c7a0696c1910961d8c3e46c8db4da7` z lokalnego `main`. Próba regresji na kodzie bazowym dała 6 niepowodzeń i 4 zaliczenia (`pytest-przed.log`). Krótki dojazd przy `trim=3,5 m` dał znak 0,5 m za wjazdem. W zwykłym dojeździe raport podał 15,0 m przy zmierzonych 14,5 m od wejścia.
- Następna komenda po korekcie `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_limit_signs_0307.py`.

- Poprawka `limit_signs.py` weryfikuje przyciętą stację względem granicy z grafu w kierunku jazdy. `pytest-po.log` potwierdza 87 zaliczonych testów z czterema bramkami. `delta.log` potwierdza identyczne instancje dla zwykłego dojazdu i próby z grafem Tykocina.
- Następna komenda pod slotem heavy `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter NavRestriction0307Tests`.

- W 81 istniejących raportach QA znaleziono 6 ograniczonych obiektów. Odtworzenie przycięcia ze stacji zapisanych wcześniej w QA potwierdziło 3 błędne kierunki na `bialystok-mickiewicza` i `dw669-wiadukt`. Korekta pomija wszystkie trzy (`audyt-kafli.log`, `delta-kafli.log`). Obejrzałem archiwalne ujęcia High clear/overcast z obu stron mostu w Tykocinie.
- Następna komenda po EditMode `git status --short` i rozliczenie wyników Unity w `WYNIKI.md`.
- Wznowienie po scaleniu main 9eadcb402 w e389b5c37. Kolejna komenda `& $wg -m pytest -q tests/gis/test_limit_signs_0307.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Po scaleniu 87/87 pytest. Potwierdzono 14/14 EditMode z poprzedniego przebiegu. Brak importu High. Kolejna komenda kontrolna `git diff --stat 9eadcb402 HEAD`.
- Raport gotowy. Lider po zajęciu slotu heavy dla każdego z dwóch kafli z WYNIKI.md wykonuje `& $wg tools/worldgen/roads/build_world.py --region $tile`, następnie import i VQA.
