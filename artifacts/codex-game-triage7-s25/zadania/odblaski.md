# B-001 · Czytelność tabliczek w światłach ciężarówki

M (WORKING_VALUE) · codex-g7-odblaski-s25 · [Wiersz backlogu](../../../docs/owner/BACKLOG-S21.md) B-001

## Zakres zapisu

- `game/Assets/_Project/Rendering/Shaders/FurnitureSign.shader`
- `game/Assets/_Project/World/Import/FurnitureSignNightQa.cs`

## Zadanie

Na aktualnym imporcie z folią typu 2 sprawdź U-4a i tabliczkę T z pozycji kierowcy. Jeśli światła wypalają treść, popraw odpowiedź materiału na kierunek obserwacji i oświetlenia bez globalnej zmiany ekspozycji.

## Odbiór

Porównaj lico i tło w tych samych kadrach nocnych z reflektorami i bez nich. Piktogram jest rozróżnialny, brak własnego świecenia po wyłączeniu oświetlenia. Pokaż także kontrolę dzienną.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła wiersza. Stosuj [zasady fali](../WYNIKI.md#wykonanie). Pracuj wyłącznie w osobnym worktree na pierwszym planie. Przy braku reprodukcji pokaż kontrolę i nie zmieniaj zachowania na ślepo. Raport przed i po oraz dowody zapisz w artifacts/codex-g7-odblaski-s25/. Po każdym kroku dopisz STATUS.md z kolejną komendą i zrób commit WIP.
