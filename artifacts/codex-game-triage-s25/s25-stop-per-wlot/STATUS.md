# B-239 · status
- Baza worktree `bdc76a220c6270f2b9350eff128a2486370025db`. Brak różnic w pięciu plikach z listy względem odczytanego main `0b32cf6efbf99605808a9c0fa2ff54069ad7ee01`. Kod generatora i oba osm_context.json są identyczne także z paczką #12 (`c4ba86cd503d`).
- Przed zmianą dwa błędy testu mieszanego (po 2 pary dla obu orientacji), sześć prób kontrolnych zielonych. Wejście w teście, log w pytest-przed.log.
- Następna komenda po przypisaniu STOP do ramienia: `& $wg -m pytest -q tests/gis/test_junction_paint.py -k same_inbound_arm`.
