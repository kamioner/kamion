# B-095 · Oktawa przy różnych fazach silnika

Rezerwa poza otwartym backlogiem. Nowa regresja dla wdrożonej pozycji. Rozmiar S (WORKING_VALUE). Źródło w docs/owner/BACKLOG-S21.md, wiersz B-095. Punkt odniesienia `tools/audio/tests/test_comb_octave_regression.py`.

## Zakres

Rozszerz syntetyczny przypadek dominującej drugiej harmonicznej o przesunięcia początku okna i deterministyczne fazy składowych. Uwzględnij kontrolę z wyraźnym tonem podstawowym.

## Dozwolony zapis

- `tools/audio/tests/test_g12_phase.py`

## Odbiór

Podaj błąd w Hz dla każdej fazy. Obecny estymator spełnia tolerancję testu odniesienia, legacy_comb myli oktawę na co najmniej jednej próbce. Bez WAV i pobierania danych.

Uruchom na pierwszym planie.

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tools/audio/tests/test_g12_phase.py
```

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Bez importu świata, zmian ustawień, pakietów i asmdef. Sprawdź istniejące pokrycie przed dodaniem testu. Jeśli scenariusz już jest, wskaż test i wynik zamiast duplikować kod. Po każdym kroku STATUS.md i commit WIP. Wyniki przed i po oraz log w artifacts/codex-g12-oktawa-s25/WYNIKI.md. Nie scalaj i nie pushuj.
