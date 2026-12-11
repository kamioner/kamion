# B-239 · status
- Baza worktree `bdc76a220c6270f2b9350eff128a2486370025db`. Brak różnic w pięciu plikach z listy względem odczytanego main `0b32cf6efbf99605808a9c0fa2ff54069ad7ee01`. Kod generatora i oba osm_context.json są identyczne także z paczką #12 (`c4ba86cd503d`).
- Przed zmianą dwa błędy testu mieszanego (po 2 pary dla obu orientacji), sześć prób kontrolnych zielonych. Wejście w teście, log w pytest-przed.log.
- Następna komenda po przypisaniu STOP do ramienia: `& $wg -m pytest -q tests/gis/test_junction_paint.py -k same_inbound_arm`.
- Rozdzieliłem przypisanie STOP według klucza (chain.id, end). Dopasowanie korzysta z surowej osi grafu i dopuszcza kierunek wlotowy. Brak jednoznacznego przypisania zostawia regułę ADR 0279 i wpis UNVERIFIED w notatkach skrzyżowania.
- Inwentaryzacja bazowa zakończona: C 0 par, Dojlidy 2 pary dla punktów STOP w sąsiedztwie skrzyżowań. Szczegóły w kafle-przed.log.
- Następna komenda: `& $wg -m pytest -q tests/gis/test_junction_paint.py tests/gis/test_furniture_signs_0120.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Zakończona inwentaryzacja danych C i Dojlid. Pary w decyzjach generatora C 0 → 0, Dojlidy 2 → 2. Brak lokalnego przypadku mieszanej kontroli z deltą oznakowania. OSM node 2999732822 w Dojlidach ma jednoznaczny wlot, 2814000935 pozostaje UNVERIFIED w klastrze.
- Regresja wykazała odczyt `Junction.stop` w teście ADR 0279. Przywróciłem właściwość podsumowania i oddzieliłem warunek awaryjny sterujący malowaniem oraz znakami. EditMode ma slot heavy.
- Następna komenda: `& $wg -m pytest -v tests/gis/test_junction_paint.py tests/gis/test_furniture_signs_0120.py tests/gis/test_signs_p1_0279.py tests/gis/test_signs_a7_0279.py tests/gis/test_unit_junctions.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
