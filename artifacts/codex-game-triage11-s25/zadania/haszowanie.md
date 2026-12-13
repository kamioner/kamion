# B-199 · Pomiar powtórnego odczytu paczek

Zadanie `codex-g11-haszowanie-s25` · S (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza ee6fe09be.

## Zakres
Dodaj licznik wywołań i bajtów SHA dla counties oraz regional_inputs w jednym przebiegu diagnostycznym inputs. Obserwuj obie lokalne referencje sha256_of i przywracaj je po wyjątku. Nie pomijaj walidacji.

Wyłączny zapis w repo poza własnym STATUS.md i raportem
- `tools/worldgen/qa/profile_input_hashes.py`
- `tests/gis/test_g11_199.py` (nowy)

## Odbiór
W tmp_path podaj tę samą paczkę obu etapom i inną tylko jednemu. Raport rozdziela odczyty, unikalne ścieżki i nadmiarowe bajty. Porównaj z rzeczywistym rozmiarem plików. Błędna suma nadal przerywa kontrolę.

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_g11_199.py
```

Stosuj CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Pracuj tylko na przydzielonej gałęzi. Testuj na pierwszym planie, na danych tymczasowych, bez Unity, build_world, zapisu do Data i bez importów świata. Po każdym kroku dopisz do STATUS.md wynik i następną komendę, zrób commit WIP. Bez push i merge. W artifacts/codex-g11-haszowanie-s25/WYNIKI.md podaj próbę przed i po, log, zmienione pliki i ograniczenia.
