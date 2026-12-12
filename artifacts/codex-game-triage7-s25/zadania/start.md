# B-223 · Od wyboru placu do reakcji na gaz

M (WORKING_VALUE) · codex-g7-start-s25 · [Wiersz backlogu](../../../docs/owner/BACKLOG-S21.md) B-223

## Zakres zapisu

- `game/Assets/_Project/Gameplay/GameBootstrap.cs`
- `tools/pcperf/tests/test_startup_trace.py`

## Zadanie

Prześledź zimny i ponowny start według ADR 0266 B-223. Porównaj pierwszą dostępną akcję menu i pierwszą widoczną reakcję z osią zdarzeń. Usuń potwierdzone powtórzenie inicjalizacji w Boot blokujące wejście.

## Odbiór

Zestaw czasy obu startów z nagraniem. Jeden wybór uruchamia plac raz, wejście trafia do pojazdu po uzyskaniu kontroli. Bez widocznej reakcji wynik pozostaje INCOMPLETE. Sam wpis ready nie wystarcza.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła wiersza. Stosuj [zasady fali](../WYNIKI.md#wykonanie). Pracuj wyłącznie w osobnym worktree na pierwszym planie. Przy braku reprodukcji pokaż kontrolę i nie zmieniaj zachowania na ślepo. Raport przed i po oraz dowody zapisz w artifacts/codex-g7-start-s25/. Po każdym kroku dopisz STATUS.md z kolejną komendą i zrób commit WIP.
