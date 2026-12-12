# B-139 · Kontrakt nadpisań zieleni

Otwarte wdrożenie offline. Rozmiar S (WORKING_VALUE). Źródło w docs/owner/BACKLOG-S21.md, wiersz B-139. Punkt odniesienia `tests/gis/test_dojlidy_0179.py`.

## Zakres

Odtwórz test_dojlidy_overrides_applied i test_region_c_uses_none_of_it. Ustal confidence wpisu krywlany-hlod-match-wall-height z historii i konwencji danych. Zawęź zakaz w C do identyfikatorów lub geometrii nasadzeń ADR 0186. Zachowaj testy pozostałych rodzajów.

## Dozwolony zapis

- `tests/gis/test_dojgreen_0186.py`
- `Data/Regions/bialystok-dojlidy/overrides.yaml`

## Odbiór

Oba testy zielone. Na kopii w pamięci usuń confidence i przemyć chronione nasadzenie do C w osobnych próbach. Każda ma zawieść ze wskazaniem wpisu, niezależne punkty mają przejść. Bez edycji geometrii.

Uruchom na pierwszym planie.

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_dojlidy_0179.py tests/gis/test_dojgreen_0186.py
```

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Bez importu świata, zmian ustawień, pakietów i asmdef. Sprawdź istniejące pokrycie przed dodaniem testu. Jeśli scenariusz już jest, wskaż test i wynik zamiast duplikować kod. Po każdym kroku STATUS.md i commit WIP. Wyniki przed i po oraz log w artifacts/codex-g12-nadpisania-s25/WYNIKI.md. Nie scalaj i nie pushuj.
