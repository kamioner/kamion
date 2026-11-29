# WYNIKI · codex-critic-w16-s25

- **FAIL** · 10/12 PASS, 2/12 FAIL. Regresja P1 w Mońkach w obu pogodach. Nowy P2 na S8 i zastany P3 na DW671. Werdykty, poprawki i wycinki w [CRITIC.md](CRITIC.md).
- **Przed i po** · 12 → 12 klatek źródłowych, po sześć kamer w obu pogodach. Przy prawym płocie w Mońkach średnia zielonego kanału próbki RGB 20 × 20 px wzrosła z 91 do 162 w Clear i z 57 do 116 w Overcast.
- **Dowody** · Obejrzano 12 plansz SBS i 18 wycinków. Wszystkie PNG mają do 960 px szerokości. Pliki w `sbs/` i `detale/`. Gałąź zadania zapisuje oba raporty i `STATUS.md`.
- **Testy fali** · Cztery budżety GIS 62/62 PASS. Pełny GIS zgłosił 7 niepowodzeń, 3282 zaliczenia, 3 pominięcia i 2 oczekiwane niepowodzenia. [Budżety](../regen-wave-16-s25/logs/budgets.log) · [pełny GIS](../regen-wave-16-s25/logs/pytest_gis.log)
- **Zakres** · Ocena gotowych PNG. Bez uruchamiania Unity, zmian w generatorze i ponawiania testów. Berberys Industrial C, kukurydza, Rynek, konkretna sosna z `drive-kozince`, otwarte szwy i migotanie w ruchu pozostają `UNVERIFIED`.
- **Następny krok dla lidera** · Otworzyć [wycinek P1 w Overcast](detale/monki-ogrodzenie-overcast.png), sprawdzić generowanie terenu i zacienienia przy płocie w `monki-e`, a po korekcie porównać `route-s0146` w High clear i overcast. Wstrzymać odbiór wizualny do usunięcia P1.
