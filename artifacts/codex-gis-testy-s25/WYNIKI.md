# GIS S25 — 22.12.2026

Uruchomienie `pwsh scripts/pytest-gis-parallel.ps1` po scaleniu 8705f509d4 zakończyło się kodem 1. Porównanie identyfikatorów z --collect-only i startów faz setup zgodne, 7583/7583. Wynik 7556 passed, 19 failed, 7 skipped, 1 xfailed, 0 errors. Cztery wskazane moduły budżetowe bez F/E. Po usunięciu powielonych klasyfikacji po scaleniu ponownie test_effective_graph_readers.py 21 passed w 111,24 s.

## Pomiary

Pełny przebieg szeregowy według zlecenia ponad 90 min (UNVERIFIED). Cztery procesy przed scaleniem 3813,25 s i 3054,75 s przy 7562 testach, po scaleniu 7170,03 s przy 7583. Brak dowodu poprawy całego zestawu względem jednego procesu. Różne rewizje i obciążenie wykluczają bezpośrednie porównanie. Czasy procesów po scaleniu od 6028,21 do 7131,17 s.

Fixture built nadal wywołuje build_network dla wszystkich 789 grafów. Jedna uporządkowana lista granic na czas fixture eliminuje ponowne czytanie plików każdego sąsiada. Bez trwałego cache sieci i dodatkowych procesów. Asercje bez zmian. test_real_every_seam_road_has_one_width przed zmianą setup 3840,32 s i call 3651,09 s, po zmianie setup 434,43 s oraz 541,66 s w dwóch wcześniejszych przebiegach, po scaleniu setup 2599,23 s i call 4,16 s. Najwolniejszy setup world_roads 5017,17 s obejmuje budowę świata wewnątrz testu w katalogu tymczasowym. Następny po szwach jest test_links_keep_tyres_on_hard_surface 1928,89 s.

## Niepowodzenia po scaleniu

| Moduł | F | Przyczyna i działanie |
|---|---:|---|
| qa_tools_0219, parsowanie i ramiona | 8 | Brak route_start.json oraz route_endpoints.json i wpisów candidates.json dla podlaskie-095-067, 096-068, 097-068, 103-147. Potrzebne końce tras do eksportu. |
| qa_tools_0219, PRG | 1 | Brak pokrycia pierścienia dalekiego planu, 1566380 m² przy (826107,11, 589975, 827251, 591723) w EPSG 2180. Uzupełnić źródła PRG. |
| tile_graph_0235 | 6 | Niespójność danych. streaming.authored.json dla podlaskie-101-117 wymaga kontekstu DW671, brak grafów 100-117 i 102-117. Walidacja przerywa budowę przed asercjami. Uzupełnić sąsiadów i ponowić kontrolę świeżości. |
| start_clear_0262 | 1 | Katalog nie obejmuje wszystkich wyeksportowanych tras po odjęciu kandydatów. Zweryfikować zakres wydania przed odświeżeniem. |
| city_budget_s25 | 1 | Katalog nie odpowiada zbiorowi generated/streetscape_qa.json po odjęciu kandydatów. Sprawdzić na danych tego samego buildu. |
| water_0210 | 1 | Brak generated/water_sources.json w dk65-grajewo-09. |
| road_fidelity | 1 | Nieaktualne skróty grafu i kodu w fidelity_qa.json. Potrzebny nowy raport z generatora. |

Nie potwierdzono błędu algorytmu ani nieaktualnej asercji w tych 19 przypadkach. Nie zmieniano ręcznie źródeł, katalogu gry ani produktów generated. Bez Unity, osobnego build_world i visual-qa. Brak zmian wizualnych.

## Dowody i dalszy krok

Załączony summary.txt zawiera wszystkie F i 30 czasów. Lokalne logi w artifacts/gis/20261222-101905, wcześniejsze pomiary w 20261221-231050/3.jsonl, 20261222-022820 i 20261222-033351. Po uzgodnieniu kompletu produktów i danych przez lidera ponowić `pwsh scripts/pytest-gis-parallel.ps1` na nieobciążonej maszynie.
