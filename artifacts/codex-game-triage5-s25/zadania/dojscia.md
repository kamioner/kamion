# B-033 · Ciągłe dojścia do drzwi na pochyłości

M · Wdrożenie · codex-g5-dojscia-s25

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* oraz wiersz B-033 w docs/owner/BACKLOG-S21.md wraz z odsyłaczami.

Z przypadków B2D9, AD84 i B155 wyprowadź minimalny przykład spadku przy wejściu. Popraw wspólną regułę rzędnych dojścia między progiem i chodnikiem. Bez wyjątków dla identyfikatorów budynków i bez edycji kafli.

## Pliki do zmiany

- `tools/worldgen/streetscape/plots.py`
- `tests/gis/test_buildings_b033.py`

## Kryterium odbioru

Pokaż profil wysokości i szczeliny na obu końcach przed i po. Wspólne krawędzie stykają się w tolerancji generatora. Na płaskiej działce geometria pozostaje poprawna. Zachowaj testy kolizji z utwardzeniem.

## Dowody

Pracuj we własnym worktree na pierwszym planie. Po kroku commit WIP i wpis do STATUS.md. Raport z SHA, komendami, liczbami przed i po oraz ograniczeniami zapisz w artifacts/codex-g5-dojscia-s25/WYNIKI.md. Niepewne wyniki oznacz UNVERIFIED. Python dla pytest i generatorów tylko przez wgpy.cmd. Bez zmian ustawień projektu, pakietów, asmdef, danych współdzielonych i kafli tile-*.
Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g5-dojscia-s25. Zwolnij przez -Release z tym samym Pool i Owner. Przy zmianie obrazu wykonaj visual-qa High clear i overcast przed i po z tej samej kamery, obejrzyj PNG. Zachowaj zielone bramki GIS.
