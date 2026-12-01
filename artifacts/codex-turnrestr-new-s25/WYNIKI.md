# Zakazy skrętu OSM dla nowych kafli D67
Gałąź `codex-turnrestr-new-s25`. Pokrycie 0/96 → 96/96; łącznie z 54 dotychczasowymi plikami repozytorium ma 150 plików.
| Etap | Nowe kafle | Kafle z relacjami | Wpisy w kaflach | Unikalne ID OSM |
|---|---:|---:|---:|---:|
| 1 | 14 | 7 | 105 | 104 |
| 2 | 13 | 7 | 28 | 26 |
| 3 | 23 | 2 | 10 | 10 |
| 4 | 8 | 6 | 15 | 15 |
| 5 | 17 | 1 | 1 | 1 |
| 6 | 21 | 2 | 15 | 14 |
| Razem | 96 | 25 | 174 | 170 |

Każdy wpis to relacja dotycząca drogi przecinającej bbox kafla. Ta sama droga może przechodzić przez kilka kafli. Dla 71 kafli zbiór jest pusty. Legalność manewrów bez relacji OSM pozostaje UNVERIFIED.
Odtworzenie w worktree: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m tools.worldgen.navgraph.build_stage_restrictions --pbf Data/raw/osm/podlaskie-261108.osm.pbf`. Drugi przebieg dał identyczne pliki. SHA-256 źródła zgodne z manifestem.
Zmienione: 96 × `Data/Regions/<id>/turn_restrictions.json`, generator `tools/worldgen/navgraph/build_stage_restrictions.py`, `tests/gis/test_stage_turn_restrictions.py`, chain/final fal 19–22, common fali 19, STATUS.md i niniejsze dowody.
Chain sprawdza JSON przed budową KRTG. Final ponownie kompiluje KRTG z aktualnego JSON także dla kafli .done. KNAV v2 przechowuje geometrię mapy; zakazy egzekwuje routing KRTG.
Weryfikacja: 165 PASS (96 przypadków GIS, cztery zestawy budżetowe, testy zakazów KRTG; log pytest.txt). Parser PowerShell przyjął skrypty fal; funkcja używana przez chain/final zaakceptowała 96 plików.
Unity, build_world i visual-qa pominięto zgodnie z zakresem. Liczba relacji odwzorowanych na krawędzie nowych grafów pozostaje UNVERIFIED do ukończenia fal.
Lider: po integracji gałęzi w projektach fal wykonać ich final.ps1 po ukończeniu chain i sprawdzić w final.log liczniki KRTG restrictions / unmapped dla kafli.
