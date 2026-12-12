# B-210 · Porównanie masek i powiatów po przesunięciu granicy

Zadanie `codex-g11-szew-s25` · M (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza ee6fe09be.

## Zakres
Dodaj narzędzie offline porównujące dwa obrysy z maskami ważnych pikseli i granicami powiatów. Wzoruj kolumny na Data/Plans/d67-etap6/pokrycie.csv i wariancie szew-07-08.patch. Bez stosowania patcha.

Wyłączny zapis w repo poza własnym STATUS.md i raportem
- `tools/worldgen/qa/seam_coverage_delta.py`
- `tests/gis/test_g11_210.py` (nowy)

## Odbiór
Na małym rastrze z NoData i dwóch syntetycznych powiatach przesuń obrys o 32 m zgodnie z B-210. Sprawdź ręcznie policzone zmiany pokrycia i listę powiatów. Raportuj NMPT osobno według datum. Rzeczywiste pokrycie pozostaje UNVERIFIED.

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_g11_210.py
```

Stosuj CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Pracuj tylko na przydzielonej gałęzi. Testuj na pierwszym planie, na danych tymczasowych, bez Unity, build_world, zapisu do Data i bez importów świata. Po każdym kroku dopisz do STATUS.md wynik i następną komendę, zrób commit WIP. Bez push i merge. W artifacts/codex-g11-szew-s25/WYNIKI.md podaj próbę przed i po, log, zmienione pliki i ograniczenia.
