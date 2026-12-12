# B-246 · Wykrywanie staczania zestawu przy ruszaniu

S (WORKING_VALUE) · codex-g7-cofniecie-s25 · [Wiersz backlogu](../../../docs/owner/BACKLOG-S21.md) B-246

## Zakres zapisu

- `tests/physics/scenarios/launch_6pct_uphill_comb.json`
- `tools/physics-runner/Tests/HillStartCrossSlopeTests.cs`

## Zadanie

Scenariusz zestawu nadal używa rollback_m. Przełącz go na istniejące launch_rollback_m i dodaj ślad samego staczania bez późniejszego ruszenia. Nie zmieniaj wspólnej semantyki starej miary.

## Odbiór

Uruchom dotnet test tools/physics-runner -c Release i scenariusz na obu masach. Samo stoczenie daje dodatnią wartość zgodną z rzutem na początkową oś, ruch tylko w bok daje zero. Pokaż obie miary na tych samych próbkach bez zmiany progu.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła wiersza. Stosuj [zasady fali](../WYNIKI.md#wykonanie). Pracuj wyłącznie w osobnym worktree na pierwszym planie. Przy braku reprodukcji pokaż kontrolę i nie zmieniaj zachowania na ślepo. Raport przed i po oraz dowody zapisz w artifacts/codex-g7-cofniecie-s25/. Po każdym kroku dopisz STATUS.md z kolejną komendą i zrób commit WIP.
