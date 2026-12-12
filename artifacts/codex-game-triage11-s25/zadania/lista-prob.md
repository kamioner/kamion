# B-116 · Wybór kilku manewrów z PowerShell

Zadanie `codex-g11-lista-prob-s25` · S (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza ee6fe09be.

## Zakres
Wyodrębnij parsowanie Only przed dostępem do urządzeń. Obsłuż listę po przecinku przez pwsh -File i tablicę. Dodaj tryb wypisania planu bez adb, blokad i instalacji. D73 pozostaje w mocy.

Wyłączny zapis w repo poza własnym STATUS.md i raportem
- `scripts/gate12-phone.ps1`
- `tests/scripts/test_g11_116.py` (nowy)

## Odbiór
Uruchom tryb planu z dwiema nazwami z A16Runs, następnie z tablicą. Wyniki są identyczne. Nieznana nazwa zwraca błąd przed adb, brak filtra zachowuje pełny plan. Bez telefonu.

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/scripts/test_g11_116.py
```

Stosuj CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Pracuj tylko na przydzielonej gałęzi. Testuj na pierwszym planie, na danych tymczasowych, bez Unity, build_world, zapisu do Data i bez importów świata. Po każdym kroku dopisz do STATUS.md wynik i następną komendę, zrób commit WIP. Bez push i merge. W artifacts/codex-g11-lista-prob-s25/WYNIKI.md podaj próbę przed i po, log, zmienione pliki i ograniczenia.
