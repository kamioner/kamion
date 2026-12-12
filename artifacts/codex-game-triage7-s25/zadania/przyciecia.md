# B-224 · Przerwy obrazu podczas jazdy na PC

S (WORKING_VALUE) · codex-g7-przyciecia-s25 · [Wiersz backlogu](../../../docs/owner/BACKLOG-S21.md) B-224

## Zakres zapisu

- `game/Assets/_Project/Telemetry/PcFrameMetricsRecorder.cs`
- `tools/pcperf/tests/test_pc_metrics.py`

## Zadanie

Zweryfikuj rejestrację długiej klatki w playerze i przerwy po utracie fokusu według B-224. Jeżeli recorder pomija czas klatki, popraw rejestrację granic okna bez uzupełniania CSV fikcyjnymi próbkami.

## Odbiór

Zestaw frames.csv i run.json z czasem rzeczywistym. Pełny przejazd ma ciągłe pokrycie, ucięty koniec i luka wewnętrzna nie dostają PASS. Pokaż oddzielnie utratę fokusu i długą klatkę.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła wiersza. Stosuj [zasady fali](../WYNIKI.md#wykonanie). Pracuj wyłącznie w osobnym worktree na pierwszym planie. Przy braku reprodukcji pokaż kontrolę i nie zmieniaj zachowania na ślepo. Raport przed i po oraz dowody zapisz w artifacts/codex-g7-przyciecia-s25/. Po każdym kroku dopisz STATUS.md z kolejną komendą i zrób commit WIP.
