# B-009 · Dojazd ciężarówki pod wiadukty DK65

M (WORKING_VALUE) · codex-g7-skrajnia-s25 · [Wiersz backlogu](../../../docs/owner/BACKLOG-S21.md) B-009

## Zakres zapisu

- `game/Assets/_Project/UI/Resources/CabDisplay/Nav/dk65-01_route.bytes`
- `tools/nav-runner/Tests/NavTruckLimitsTests.cs`

## Zadanie

DK65-01 jest na liście redo-priorytet.txt raportu codex-b009-clearance-s25. Zgodnie z ADR 0358 odśwież jego KRTG ze spójnego grafu z design_clearance_m. Użyj kopii w artifacts. Zachowaj pierwszeństwo jawnych ograniczeń i oddziel prześwit projektowy od zakazu.

## Odbiór

Porównaj listy krawędzi i decyzje planera przed i po. W nav-runner sprawdź jawny limit poniżej wysokości zestawu, równy jej i brak tagu. Podaj rzeczywisty przykład trasy lub oznacz brak przypadku w danych.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła wiersza. Stosuj [zasady fali](../WYNIKI.md#wykonanie). Pracuj wyłącznie w osobnym worktree na pierwszym planie. Przy braku reprodukcji pokaż kontrolę i nie zmieniaj zachowania na ślepo. Raport przed i po oraz dowody zapisz w artifacts/codex-g7-skrajnia-s25/. Po każdym kroku dopisz STATUS.md z kolejną komendą i zrób commit WIP.
