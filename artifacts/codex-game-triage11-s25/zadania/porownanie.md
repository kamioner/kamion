# B-253 · Porównanie płynności na tej samej trasie

Zadanie `codex-g11-porownanie-s25` · M (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza ee6fe09be.

## Zakres
Dodaj osobne CLI porównujące dwa zapisy według ADR 0266 i 0269. Wykorzystaj odczyt metadanych z sweep/analyze.py. Kontrola API całej serii nie potwierdza zgodności trasy pary.

Wyłączny zapis w repo poza własnym STATUS.md i raportem
- `tools/pcperf/sweep/compare_runs.py`
- `tools/pcperf/tests/test_g11_253.py` (nowy)

## Odbiór
Zgodna para daje różnicę p95 w ms w kierunku B minus A. Zmień kolejno trasę, API, rozdzielczość, tier, limit FPS i synchronizację. Każda zmiana wskazuje pole i blokuje różnicę. Brak danych daje UNVERIFIED.

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tools/pcperf/tests/test_g11_253.py
```

Stosuj CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Pracuj tylko na przydzielonej gałęzi. Testuj na pierwszym planie, na danych tymczasowych, bez Unity, build_world, zapisu do Data i bez importów świata. Po każdym kroku dopisz do STATUS.md wynik i następną komendę, zrób commit WIP. Bez push i merge. W artifacts/codex-g11-porownanie-s25/WYNIKI.md podaj próbę przed i po, log, zmienione pliki i ograniczenia.
