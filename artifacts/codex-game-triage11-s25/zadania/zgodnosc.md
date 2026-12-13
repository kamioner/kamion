# B-249 · Kiedy pomiar klatek może zaliczyć bramkę

Zadanie `codex-g11-zgodnosc-s25` · S (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza ee6fe09be.

## Zakres
evaluate zapisuje cross_check obok werdyktu. Powiąż wynik porównania inGame z CSV z kwalifikacją pomiaru według ADR 0266.

Wyłączny zapis w repo poza własnym STATUS.md i raportem
- `tools/pcperf/pc_metrics.py`
- `tools/pcperf/tests/test_g11_249.py` (nowy)

## Odbiór
Na identycznym CSV zmień osobno liczność i percentyl poza tolerancją. Każdy konflikt wyklucza PASS i gate_eligible oraz podaje pole. Zgodna para zachowuje wynik. Osobno sprawdź brak inGame.

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tools/pcperf/tests/test_g11_249.py
```

Stosuj CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Pracuj tylko na przydzielonej gałęzi. Testuj na pierwszym planie, na danych tymczasowych, bez Unity, build_world, zapisu do Data i bez importów świata. Po każdym kroku dopisz do STATUS.md wynik i następną komendę, zrób commit WIP. Bez push i merge. W artifacts/codex-g11-zgodnosc-s25/WYNIKI.md podaj próbę przed i po, log, zmienione pliki i ograniczenia.
