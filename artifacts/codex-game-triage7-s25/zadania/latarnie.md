# B-094 · Równy rytm światła na Andersa i Maczka

M (WORKING_VALUE) · codex-g7-latarnie-s25 · [Wiersz backlogu](../../../docs/owner/BACKLOG-S21.md) B-094

## Zakres zapisu

- `game/Assets/_Project/Rendering/Runtime/Sky/StreetLamps.cs`
- `game/Assets/_Project/Tests/EditMode/DuskStreetLampTests.cs`

## Zadanie

Po potwierdzeniu aktualnych rzędów z raportu B-094 przejedź nocą każdą aleję osobno. Sprawdź, czy kolejne oprawy między jezdniami są przypisane do właściwych źródeł. Popraw tylko potwierdzone pominięcie lub podwojenie w High.

## Odbiór

Porównaj pozycje podstaw z identyfikatorami aktywnych lamp i profilem jasności drogi. Brak podwójnego źródła i nagłej ciemnej przerwy pod czynną oprawą. Bez zmian barwy, limitu świateł i obsługi szwu.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła wiersza. Stosuj [zasady fali](../WYNIKI.md#wykonanie). Pracuj wyłącznie w osobnym worktree na pierwszym planie. Przy braku reprodukcji pokaż kontrolę i nie zmieniaj zachowania na ślepo. Raport przed i po oraz dowody zapisz w artifacts/codex-g7-latarnie-s25/. Po każdym kroku dopisz STATUS.md z kolejną komendą i zrób commit WIP.
