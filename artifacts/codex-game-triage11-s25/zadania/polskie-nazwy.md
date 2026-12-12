# B-172 · Polskie nazwy w sumach kontrolnych ZIP

Zadanie `codex-g11-polskie-nazwy-s25` · S (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza ee6fe09be.

## Zakres
W _write_zip zastąp stratne kodowanie listy SHA256SUMS.txt przez UTF-8. Zachowaj separator i LF. Wzoruj wejście na tests/dist/test_package_windows.py.

Wyłączny zapis w repo poza własnym STATUS.md i raportem
- `scripts/package-windows.py`
- `tests/dist/test_g11_172.py` (nowy)

## Odbiór
Spakuj plik Łódź/żółć.txt i plik ASCII. Po odczycie listy każda nazwa wskazuje dokładny wpis ZIP i zgadza się z manifestem, a ponowne SHA256 treści daje wpisaną sumę.

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/dist/test_g11_172.py
```

Stosuj CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Pracuj tylko na przydzielonej gałęzi. Testuj na pierwszym planie, na danych tymczasowych, bez Unity, build_world, zapisu do Data i bez importów świata. Po każdym kroku dopisz do STATUS.md wynik i następną komendę, zrób commit WIP. Bez push i merge. W artifacts/codex-g11-polskie-nazwy-s25/WYNIKI.md podaj próbę przed i po, log, zmienione pliki i ograniczenia.
