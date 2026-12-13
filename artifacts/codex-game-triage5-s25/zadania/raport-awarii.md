# B-229 · Jasna informacja o brakującym raporcie awarii

S · Wdrożenie · codex-g5-raport-awarii-s25

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* oraz wiersz B-229 w docs/owner/BACKLOG-S21.md wraz z odsyłaczami.

W trybie -NoCrashes wyjaśnij w konsoli i podsumowaniu paczki, że pominięto także tekst raportu Unity. Przy braku Player.log wskaż brak danych z sesji i sposób ponowienia po świadomym wyborze. Zachowaj zakres prywatności.

## Pliki do zmiany

- `scripts/collect-logs.ps1`
- `tests/dist/test_collect_logs.py`

## Kryterium odbioru

Na syntetycznym katalogu z tekstem i zrzutem, bez Player.log, sprawdź komunikat i zawartość ZIP w obu trybach. Tryb ograniczony nie dołącza żadnego pliku awarii ani prywatnych ścieżek. Nie wysyłaj paczki.

## Dowody

Pracuj we własnym worktree na pierwszym planie. Po kroku commit WIP i wpis do STATUS.md. Raport z SHA, komendami, liczbami przed i po oraz ograniczeniami zapisz w artifacts/codex-g5-raport-awarii-s25/WYNIKI.md. Niepewne wyniki oznacz UNVERIFIED. Python dla pytest i generatorów tylko przez wgpy.cmd. Bez zmian ustawień projektu, pakietów, asmdef, danych współdzielonych i kafli tile-*.
Próby wykonaj na lokalnych kopiach testowych.
