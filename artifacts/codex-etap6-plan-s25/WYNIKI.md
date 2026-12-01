# Wyniki dla właściciela · etap 6 DW670

Gałąź codex-etap6-plan-s25. Plan Moniek, Goniądza i okolic Suchowoli jest gotowy do przeglądu.
Przed etapem zdefiniowano 8 z 29 komórek osi (Mońki i 7 kafli DK65 etapu 3). Po etapie 29/29. Z 47,803 km przejazdu 34,487 km przypada na 21 nowych kafli.
Zmieniono Data/Plans/d67-etap6/ (plan i 10 CSV), Data/Regions/dw670-01…21/ (42 definicje YAML/JSON), Data/build_regions.d67-etap6.json, koniec tools/worldgen/regions.py, tests/gis/test_d67_etap6.py i STATUS.md. Skrypty pomiarowe są obok raportu.
30 przekroczeń granic, w tym 07 → 06 na DK65 oraz 21 → 20 przy Suchowoli. Kafel dw670-12 ma 100,87 m osi i wymaga streamingu.
Do pozyskania po 40 unikalnych arkuszy NMT i ORTO, NMPT dla wszystkich 21 rdzeni oraz po trzy paczki powiatowe dla 2001 i 2011. Przed generacją rozszerzyć PRG i okno ekstrakcji OSM.
40 wpisów o dostępie i ograniczeniach z OSM, w tym maxaxleload=10 na DK65. 26 kandydatów na punkty zleceń. Bramy i manewry zestawu pozostają UNVERIFIED.
Dowody pomiarowe zawierają przejazd.csv, szwy.csv, pokrycie.csv, hgv.csv i zlecenia.csv. Log testy.txt potwierdza 113 zaliczonych testów etapów 1–4 i 6 oraz czterech wymaganych zestawów budżetowych.
Zakres obejmował plan offline. Dane nie były pobierane. Unity, build_world, generacja scen, QA High clear/overcast i pomiar wydajności nowych kafli pozostają na etap wykonawczy po buildzie #11.
Następny krok lidera po pomiarach #11: git diff main...codex-etap6-plan-s25 -- Data/Plans/d67-etap6 Data/build_regions.d67-etap6.json tools/worldgen/regions.py
