# B-037 · Zaparkowane auta z miejscem dla pieszych

M (WORKING_VALUE) · codex-g7-parkowanie-s25 · [Wiersz backlogu](../../../docs/owner/BACKLOG-S21.md) B-037

## Zakres zapisu

- `tools/worldgen/streetscape/life.py`
- `tools/worldgen/streetscape/sources.py`
- `tests/gis/test_roadside_parking_b037.py`

## Zadanie

Rozszerz obsługę half_on_kerb tylko dla odcinka z udokumentowanym wolnym pasem chodnika i geometrią krawężnika. Sprawdź pełny obrys pojazdu. Brak danych lub kryterium przejścia oznacza pominięcie miejsca.

## Odbiór

W próbie dodatniej auto stoi na dozwolonym pasie. Wąski chodnik, przeszkoda i brak szerokości dają zero nowych aut. Porównaj powierzchnię kolizji z pasem ruchu i przejściem. Zachowaj wynik street_side.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła wiersza. Stosuj [zasady fali](../WYNIKI.md#wykonanie). Pracuj wyłącznie w osobnym worktree na pierwszym planie. Przy braku reprodukcji pokaż kontrolę i nie zmieniaj zachowania na ślepo. Raport przed i po oraz dowody zapisz w artifacts/codex-g7-parkowanie-s25/. Po każdym kroku dopisz STATUS.md z kolejną komendą i zrób commit WIP.
