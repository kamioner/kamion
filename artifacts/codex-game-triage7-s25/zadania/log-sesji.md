# B-228 · Dołączenie właściwego logu po awarii gry

S (WORKING_VALUE) · codex-g7-log-sesji-s25 · [Wiersz backlogu](../../../docs/owner/BACKLOG-S21.md) B-228

## Zakres zapisu

- `scripts/collect-logs.ps1`
- `tests/dist/test_collect_logs.py`

## Zadanie

Dodaj jawny opcjonalny wybór logu launchera z -logFile do lokalnego ZIP. Stosuj tę samą anonimizację co dla Player.log i oznacz pochodzenie. Nie wyszukuj plików poza wskazaną ścieżką.

## Odbiór

Dwa uruchomienia z różnymi znacznikami i ścieżką ze spacją. Wybrany załącznik odpowiada sesji, plik nieobecny daje czytelną informację bez podstawienia innego. Bez parametru zachowaj dotychczasowe działanie.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła wiersza. Stosuj [zasady fali](../WYNIKI.md#wykonanie). Pracuj wyłącznie w osobnym worktree na pierwszym planie. Przy braku reprodukcji pokaż kontrolę i nie zmieniaj zachowania na ślepo. Raport przed i po oraz dowody zapisz w artifacts/codex-g7-log-sesji-s25/. Po każdym kroku dopisz STATUS.md z kolejną komendą i zrób commit WIP.
