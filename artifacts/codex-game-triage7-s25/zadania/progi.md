# B-035 · Widoczne wejścia do budynków na spadku

M (WORKING_VALUE) · codex-g7-progi-s25 · [Wiersz backlogu](../../../docs/owner/BACKLOG-S21.md) B-035

## Zakres zapisu

- `tools/worldgen/streetscape/foundation_grade.py`
- `tests/gis/test_foundation_grade_b035.py`

## Zadanie

Odtwórz pozostałe zasłonięte otwory na prywatnej próbce conform z raportu codex-b035b-floors-s25. Dla jednego potwierdzonego przypadku popraw obsługę progu w FoundationGrade.apply z zachowaniem maski keep. Bez włączania odrzuconych opcji regionu.

## Odbiór

Zestaw liczbę zasłoniętych otworów i zakopanych parterów na identycznej próbce. Pierwsza spada, druga nie rośnie. Test potwierdza niezmienność jezdni i brak wiszącego progu.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła wiersza. Stosuj [zasady fali](../WYNIKI.md#wykonanie). Pracuj wyłącznie w osobnym worktree na pierwszym planie. Przy braku reprodukcji pokaż kontrolę i nie zmieniaj zachowania na ślepo. Raport przed i po oraz dowody zapisz w artifacts/codex-g7-progi-s25/. Po każdym kroku dopisz STATUS.md z kolejną komendą i zrób commit WIP.
