# B-250 · Szczyt pamięci przy starcie i w jeździe

Zadanie `codex-g11-pamiec-s25` · S (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza ee6fe09be.

## Zakres
Dodaj raport CLI do istniejących CSV pamięci i procesu. Odczytaj granicę rozgrzewki zgodnie z pc_metrics.analyze i ADR 0266. Zachowaj obecne reguły bramki.

Wyłączny zapis w repo poza własnym STATUS.md i raportem
- `tools/pcperf/memory_windows.py`
- `tools/pcperf/tests/test_g11_250.py` (nowy)

## Odbiór
Na próbkach z najwyższym RAM przed granicą i najwyższym VRAM za nią pokaż dla obu metryk wartość oraz czas maksimum pełnego i po rozgrzewce. Próbka na granicy ma jednoznaczny wynik. Puste okno daje UNVERIFIED.

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tools/pcperf/tests/test_g11_250.py
```

Stosuj CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Pracuj tylko na przydzielonej gałęzi. Testuj na pierwszym planie, na danych tymczasowych, bez Unity, build_world, zapisu do Data i bez importów świata. Po każdym kroku dopisz do STATUS.md wynik i następną komendę, zrób commit WIP. Bez push i merge. W artifacts/codex-g11-pamiec-s25/WYNIKI.md podaj próbę przed i po, log, zmienione pliki i ograniczenia.
