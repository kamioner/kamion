# Budżet miasta B + C · 30.11.2026

Gałąź `codex-city-budget-b-s25`. B obejmuje dziesięć kafli i oba tiery treści. Wystarcza reimport scen z tych samych GLB. A można odtworzyć argumentem Unity `-cityBudget A`.
C obejmuje 54 kafle, cztery typy i 108 par kafel/tier. Test GIS wykorzystuje osobne limity frame_estimate według typu oraz liczy DC i tris widocznych siatek. Importer zapisuje koszt kamer. Macierz playera stosuje progi właściciela.
Zmiany kodu: WorldSceneBuilder.cs, SceneStats.cs, test_city_budget_s25.py, city_budget_matrix.py, city_chunk_budget.py. Dokumentacja: ADR 0282 i STATUS.md.
Testy: 119 PASS, w tym test_budget_0221, test_typology_0238, test_world_v31 i test_hero_bridge. Dowód: pytest.log.
Model GLB (chunks.csv, maksima po kamerach): Wygoda High A→B 2 806 608→2 541 857 tris i 1917→1878 DC. Bojary High 2 252 551→2 104 021 tris i 1716→1685 DC. Maksima tris i DC mogą przypadać na inne kamery.
Player #11 (build11.csv), p95 przed zmianą: kabina Bojary High 7 223 661 tris / 4142 DC, Low 2 547 608 / 2401; Wygoda High 6 103 217 / 3882. W 24 pomiarach city/cab jest 12 przekroczeń. Dla 90 par kafel/tier brak pomiaru city/cab.
Edytor Win64 PC High 1920×1080, pojedynczy kafel, clear i overcast. SceneStats + instancje, widok główny przed batchingiem. Tris i DC identyczne dla obu pogód (editor.csv).
| Kadr | Tris A → B | DC A → B |
|---|---:|---:|
| Bojary, cab-driver na route_s=612,27 m | 2 403 526 → 2 105 098 | 1541 → 1527 |
| Wygoda, roundabout_01_above | 3 132 348 → 2 922 604 | 2141 → 2114 |

Oględziny ośmiu PNG i niezależny przegląd czterech par: PASS dla statycznych kadrów. Na Bojarach czytelne barierki i dachy nad lewym murem. Na Wygodzie uproszczenie elewacji dalszych domów za rondem po prawej, ciągła linia dachów, czytelne przejścia i wyspy. Porównania w A/ i B/, oryginały w rozdzielczości 1920×1080.
Ograniczenia: estymacja edytora pomija dodatkowe przebiegi lusterek i cieni. Obie klasy IV renderowały w kabinie. Brak przejazdu przez próg LOD oraz p95 playera po B (UNVERIFIED). Brak lokalnego zdjęcia asphalt_detail_photo dotyczy obu wariantów.
Lider: reimportować dziesięć scen w High i Low, wykonać nowy build Windows i powtórzyć city/cab z lusterkami oraz streamingiem. Najpierw sprawdzić p95 DC na Bojarach i Wygodzie. Do powtórzenia kadrów z worktree: `pwsh artifacts/codex-city-budget-b-s25/compare.ps1`.
