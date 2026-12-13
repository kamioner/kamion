# B-208 · Granice roczników ortofotomapy na osi

Zadanie `codex-g11-roczniki-s25` · M (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza ee6fe09be.

## Zakres
Dodaj CLI przecinające zadaną polilinię z maskami ORTO we wspólnym metrycznym układzie. Rok pobierz z Data/Plans/d67-etap4/arkusze.csv. Uwzględnij N-34-107-A-d-4-3 z 2022. Nie wyprowadzaj granic z samego CSV.

Wyłączny zapis w repo poza własnym STATUS.md i raportem
- `tools/worldgen/qa/ortho_year_breaks.py`
- `tests/gis/test_g11_208.py` (nowy)

## Odbiór
Na syntetycznych maskach 2024–2022–2024 wypisz obie zmiany z odległością od początku i godłami. Dwa sąsiednie pola tego samego roku nie dają zmiany roku. Luka i nakładanie mają osobne statusy.

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_g11_208.py
```

Stosuj CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Pracuj tylko na przydzielonej gałęzi. Testuj na pierwszym planie, na danych tymczasowych, bez Unity, build_world, zapisu do Data i bez importów świata. Po każdym kroku dopisz do STATUS.md wynik i następną komendę, zrób commit WIP. Bez push i merge. W artifacts/codex-g11-roczniki-s25/WYNIKI.md podaj próbę przed i po, log, zmienione pliki i ograniczenia.
