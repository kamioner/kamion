# B-226 · Płynny powrót z placu do menu

M (WORKING_VALUE) · codex-g7-powroty-s25 · [Wiersz backlogu](../../../docs/owner/BACKLOG-S21.md) B-226

## Zakres zapisu

- `game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs`
- `tools/pcperf/tests/test_boot_memory.py`

## Zadanie

Wykonaj trzy pełne powroty według docs/owner/B-226.md. Zidentyfikuj obiekty lub subskrypcje pozostawione przez DrivingLabBootstrap. Usuń tylko potwierdzony wyciek w cyklu wyjścia.

## Odbiór

Pokaż mediany pamięci Boot i liczby żywych instancji po każdym cyklu. Brak kolejnych kopii zasobu i zdublowanych reakcji sterowania. Zachowaj zamierzone cache i możliwość ponownego ruszenia.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła wiersza. Stosuj [zasady fali](../WYNIKI.md#wykonanie). Pracuj wyłącznie w osobnym worktree na pierwszym planie. Przy braku reprodukcji pokaż kontrolę i nie zmieniaj zachowania na ślepo. Raport przed i po oraz dowody zapisz w artifacts/codex-g7-powroty-s25/. Po każdym kroku dopisz STATUS.md z kolejną komendą i zrób commit WIP.
