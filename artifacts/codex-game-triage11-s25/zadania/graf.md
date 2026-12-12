# B-194 · Ta sama suma grafu na Windows i Linux

Zadanie `codex-g11-graf-s25` · S (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza ee6fe09be.

## Zakres
W anchor_files porównuj roads.graph.json według normalizacji LF z roads/build_world.py i ADR 0173. Pozostaw binarne sumy bez zmian.

Wyłączny zapis w repo poza własnym STATUS.md i raportem
- `tools/worldgen/wave_preflight.py`
- `tests/gis/test_g11_194.py` (nowy)

## Odbiór
Dla jednego syntetycznego manifestu warianty LF i CRLF przechodzą verify. Zmiana wartości w grafie przy niezmienionym manifeście jest wykrywana.

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_g11_194.py
```

Stosuj CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Pracuj tylko na przydzielonej gałęzi. Testuj na pierwszym planie, na danych tymczasowych, bez Unity, build_world, zapisu do Data i bez importów świata. Po każdym kroku dopisz do STATUS.md wynik i następną komendę, zrób commit WIP. Bez push i merge. W artifacts/codex-g11-graf-s25/WYNIKI.md podaj próbę przed i po, log, zmienione pliki i ograniczenia.
