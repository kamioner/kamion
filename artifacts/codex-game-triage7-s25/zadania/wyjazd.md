# B-150 · Prowadzenie zestawu na wyjeździe z Bieżeństwa

M (WORKING_VALUE) · codex-g7-wyjazd-s25 · [Wiersz backlogu](../../../docs/owner/BACKLOG-S21.md) B-150

## Zakres zapisu

- `game/Assets/_Project/Input/PathFollowerDriverInput.cs`
- `tests/physics/test_swept_path_gate3.py`

## Zadanie

Porównaj tor automatycznego kierowcy z G3-A_lane-v15 i G3-A_wide-v15 przy s około 366 m. Sprawdź najpierw, czy kontroler obsługuje odtwarzany przejazd. Jeśli ścina mimo dostępnego szerokiego toru, popraw prowadzenie po zadanej trajektorii bez lokalnego wyjątku.

## Odbiór

Pokaż minima odległości opon i obrys naczepy dla obu torów oraz log sterowania Win64. Szeroki tor mieści się w tolerancji, ciasny pozostaje kontrolą ujemną. Nie zmieniaj TOL, ręcznego sterowania ani trasy.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła wiersza. Stosuj [zasady fali](../WYNIKI.md#wykonanie). Pracuj wyłącznie w osobnym worktree na pierwszym planie. Przy braku reprodukcji pokaż kontrolę i nie zmieniaj zachowania na ślepo. Raport przed i po oraz dowody zapisz w artifacts/codex-g7-wyjazd-s25/. Po każdym kroku dopisz STATUS.md z kolejną komendą i zrób commit WIP.
