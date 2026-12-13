# B-169 · Skróty wyłącznie do dostępnych regionów

S · Wdrożenie · codex-g5-skroty-s25

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* oraz wiersz B-169 w docs/owner/BACKLOG-S21.md wraz z odsyłaczami.

W build_scenes i launcher_ships rozdziel potwierdzone sceny od listy żądanej. Gdy RegionsAllowMissing może pominąć region i brak logu, pomiń niepotwierdzony skrót regionalny z ostrzeżeniem. Zachowaj start podstawowy.

## Pliki do zmiany

- `scripts/package-windows.py`
- `tests/dist/test_package_windows.py`

## Kryterium odbioru

Sprawdź archiwum z pełnym logiem, logiem bez jednego regionu i bez logu. Żaden skrót nie kieruje do pominiętej sceny. Test test_region_launcher_build_log_wins nadal przechodzi. Dołącz listy CMD z ZIP.

## Dowody

Pracuj we własnym worktree na pierwszym planie. Po kroku commit WIP i wpis do STATUS.md. Raport z SHA, komendami, liczbami przed i po oraz ograniczeniami zapisz w artifacts/codex-g5-skroty-s25/WYNIKI.md. Niepewne wyniki oznacz UNVERIFIED. Python dla pytest i generatorów tylko przez wgpy.cmd. Bez zmian ustawień projektu, pakietów, asmdef, danych współdzielonych i kafli tile-*.
Próby wykonaj na lokalnych kopiach testowych.
