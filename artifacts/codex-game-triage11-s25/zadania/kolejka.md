# B-197 · Wykrywanie literówek w wyborze regionów

Zadanie `codex-g11-kolejka-s25` · S (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza ee6fe09be.

## Zakres
W regional_inputs porównaj cały filtr tiles z queue.csv przed weryfikacją i zapisem. Wypisz wszystkie nieznane ID w stabilnym porządku.

Wyłączny zapis w repo poza własnym STATUS.md i raportem
- `tools/worldgen/wave_inputs.py`
- `tests/gis/test_g11_197.py` (nowy)

## Odbiór
Na planie pilot odrzuć pliot oraz listę pilot,pliot bez utworzenia indeksu. Sam pilot działa. Pusta lista nadal oznacza całość.

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_g11_197.py
```

Stosuj CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Pracuj tylko na przydzielonej gałęzi. Testuj na pierwszym planie, na danych tymczasowych, bez Unity, build_world, zapisu do Data i bez importów świata. Po każdym kroku dopisz do STATUS.md wynik i następną komendę, zrób commit WIP. Bez push i merge. W artifacts/codex-g11-kolejka-s25/WYNIKI.md podaj próbę przed i po, log, zmienione pliki i ograniczenia.
