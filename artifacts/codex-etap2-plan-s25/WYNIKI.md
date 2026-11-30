# Wyniki · etap 2 DW678

Gałąź codex-etap2-plan-s25. Plan gotowy do przeglądu. Zmiany merytoryczne i testy w commicie 3a2d0695a.
- Rejestr 69 → 82 definicje. Oś 23,45 km, w tym 21,14 km na 13 nowych kaflach. Plan łączy je z Krywlanami i dw669-wiadukt przez 14 szwów.
- Pliki: Data/Plans/d67-etap2/ (plan, sześć tabel), Data/Regions/dw678-01…13/ (26 definicji i zestawów punktów), Data/build_regions.d67-etap2.json, tools/worldgen/regions.py, tests/gis/test_d67_etap2.py, STATUS.md.
- Braki: po 26 godeł NMT i ortofoto oraz BDOT10k, LoD1 i LoD2 dla powiatu 2013. Pierwszy kafel ma 30,23% pokrycia NMT i 30,25% ortofoto, pozostałe po 0%.
- HGV: 11 wpisów OSM w pasie 100 m. Szczególnie sprawdzić drogi w195465532 (10 t) i w617685036 (zakaz HGV i 3,5 t), które dotykają osi. Trzy proponowane miejsca dostaw wymagają sprawdzenia dojazdu.
- Dowody: plan.py, hgv.py, testy.txt. Powtórzenie generatora zachowało treść danych; 93 testy przeszły, w tym etap 1, etap 2 i wszystkie cztery wskazane moduły budżetowe.
- Zakres tej fali obejmował plan offline. Bez pobierania, Unity, build_world i renderów podczas pomiarów #11. Przejezdność kierunkowa, wydajność i wizualny odbiór nowych scen pozostają UNVERIFIED.
- Następny krok lidera: git diff 7f70d7e72...codex-etap2-plan-s25 --stat. Po przeglądzie potwierdzić roczniki i pozyskać dane według arkusze.csv i paczki-powiatowe.csv; pierwszym odcinkiem do odbioru jest Wiadukt → dw678-01.
