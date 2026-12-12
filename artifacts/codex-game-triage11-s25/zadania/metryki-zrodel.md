# B-198 · Konflikty pochodzenia arkuszy

Zadanie `codex-g11-metryki-zrodel-s25` · S (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza ee6fe09be.

## Zakres
Dodaj samodzielny audyt CLI przed regional_inputs. Grupuj arkusze według docelowego indeksu z wave_inputs.py. Porównaj license, attribution, provider i product przed wyborem wspólnej metryki.

Wyłączny zapis w repo poza własnym STATUS.md i raportem
- `tools/worldgen/qa/check_sheet_metadata.py`
- `tests/gis/test_g11_198.py` (nowy)

## Odbiór
Zgodne arkusze przechodzą. Konflikt dowolnego pola lub brak wartości daje niezerowy kod, pole i oba identyfikatory niezależnie od kolejności. Oddzielne produkty w różnych indeksach nie kolidują.

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_g11_198.py
```

Stosuj CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Pracuj tylko na przydzielonej gałęzi. Testuj na pierwszym planie, na danych tymczasowych, bez Unity, build_world, zapisu do Data i bez importów świata. Po każdym kroku dopisz do STATUS.md wynik i następną komendę, zrób commit WIP. Bez push i merge. W artifacts/codex-g11-metryki-zrodel-s25/WYNIKI.md podaj próbę przed i po, log, zmienione pliki i ograniczenia.
