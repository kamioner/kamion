# B-195 · Odświeżanie warstwy po zmianie ZIP

Zadanie `codex-g11-archiwum-s25` · M (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza ee6fe09be.

## Zakres
extract_from_zip ufa istnieniu celu. Powiąż ponowne użycie z treścią członu archiwum. Zachowaj atomic_output i kontrakt ścieżki z ADR 0166.

Wyłączny zapis w repo poza własnym STATUS.md i raportem
- `tools/worldgen/build_region.py`
- `tests/gis/test_g11_195.py` (nowy)

## Odbiór
Dwa ZIP z identyczną nazwą i rozmiarem członu, ale innymi bajtami, zwracają kolejno właściwe dane. Powtórzenie nie przepisuje celu. Błąd odczytu nie niszczy poprzedniej kopii.

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_g11_195.py
```

Stosuj CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Pracuj tylko na przydzielonej gałęzi. Testuj na pierwszym planie, na danych tymczasowych, bez Unity, build_world, zapisu do Data i bez importów świata. Po każdym kroku dopisz do STATUS.md wynik i następną komendę, zrób commit WIP. Bez push i merge. W artifacts/codex-g11-archiwum-s25/WYNIKI.md podaj próbę przed i po, log, zmienione pliki i ograniczenia.
