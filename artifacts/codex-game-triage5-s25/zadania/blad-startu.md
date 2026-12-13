# B-215 · Czytelny błąd skrótu przed menu

S · Wdrożenie · codex-g5-blad-startu-s25

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* oraz wiersz B-215 w docs/owner/BACKLOG-S21.md wraz z odsyłaczami.

W launcher_text obsłuż brak EXE i natychmiastowe zakończenie procesu z błędem. Pokaż krótki polski komunikat z kodem i wskazaniem sposobu zebrania logów. Zachowaj argumenty oraz szybki powrót skrótu przy poprawnym starcie.

## Pliki do zmiany

- `scripts/postbuild-windows.py`
- `tests/dist/test_postbuild_windows.py`

## Kryterium odbioru

Na atrapie z B-215 uruchom skrót z obcego katalogu i ścieżki z polskimi znakami. Kod 23 jest widoczny i zwracany, brak EXE daje błąd, działający proces startuje raz. Zapisz stdout, stderr i kod.

## Dowody

Pracuj we własnym worktree na pierwszym planie. Po kroku commit WIP i wpis do STATUS.md. Raport z SHA, komendami, liczbami przed i po oraz ograniczeniami zapisz w artifacts/codex-g5-blad-startu-s25/WYNIKI.md. Niepewne wyniki oznacz UNVERIFIED. Python dla pytest i generatorów tylko przez wgpy.cmd. Bez zmian ustawień projektu, pakietów, asmdef, danych współdzielonych i kafli tile-*.
Próby wykonaj na lokalnych kopiach testowych.
