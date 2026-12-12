# B-201 · Regresje deterministyczności w CI

Zadanie `codex-g11-testy-ci-s25` · S (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza ee6fe09be.

## Zakres
Dodaj w istniejącym środowisku GIS jawne uruchomienie test_determinism_0173.py, test_perf_0281.py i test_profile_build_world.py z tools/worldgen/tests. Nie rozszerzaj selekcji na eksport tekstur.

Wyłączny zapis w repo poza własnym STATUS.md i raportem
- `.github/workflows/ci.yml`
- `tools/worldgen/tests/test_g11_201.py` (nowy)

## Odbiór
Nowy test sprawdza listę ścieżek w workflow i brak maskowania błędów. Uruchom też wskazane trzy pliki lokalnie przez wgpy. Podaj liczności i kod wyjścia. Bez publikacji workflow.

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tools/worldgen/tests/test_g11_201.py tools/worldgen/tests/test_determinism_0173.py tools/worldgen/tests/test_perf_0281.py tools/worldgen/tests/test_profile_build_world.py
```

Stosuj CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Pracuj tylko na przydzielonej gałęzi. Testuj na pierwszym planie, na danych tymczasowych, bez Unity, build_world, zapisu do Data i bez importów świata. Po każdym kroku dopisz do STATUS.md wynik i następną komendę, zrób commit WIP. Bez push i merge. W artifacts/codex-g11-testy-ci-s25/WYNIKI.md podaj próbę przed i po, log, zmienione pliki i ograniczenia.
