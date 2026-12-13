# B-038 · Widoczna granica przejezdnej drogi

S (WORKING_VALUE) · codex-g7-koniec-drogi-s25 · [Wiersz backlogu](../../../docs/owner/BACKLOG-S21.md) B-038

## Zakres zapisu

- `game/Assets/_Project/World/Import/WorldEdgeBuilder.cs`
- `game/Assets/_Project/Tests/EditMode/WorldEdgeClosureDeckTests.cs`

## Zadanie

Sprawdź na gotowym imporcie C ustawienie U-20b i pary U-35 względem jezdni na końcu drogi na obiekcie. Skoryguj potwierdzone osadzenie względem terenu zamiast pomostu. Pomiń rozdzielanie sąsiednich wylotów.

## Odbiór

Widok z kabiny Low i High pokazuje obie lampy, dolna krawędź zapory nie przenika płyty. Test z pomostem powyżej gruntu zachowuje wysokość jezdni i przechodzi też dla drogi w poziomie terenu.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła wiersza. Stosuj [zasady fali](../WYNIKI.md#wykonanie). Pracuj wyłącznie w osobnym worktree na pierwszym planie. Przy braku reprodukcji pokaż kontrolę i nie zmieniaj zachowania na ślepo. Raport przed i po oraz dowody zapisz w artifacts/codex-g7-koniec-drogi-s25/. Po każdym kroku dopisz STATUS.md z kolejną komendą i zrób commit WIP.
