# B-111 · Wykrywanie niepełnego zestawu kadrów

Proponowany test pozostałego zakresu. Pełny odbiór pozostaje osobny. Rozmiar S (WORKING_VALUE). Źródło w docs/owner/BACKLOG-S21.md, wiersz B-111. Punkt odniesienia `scripts/gate3_evidence.py`.

## Zakres

Na małym syntetycznym manifeście sprawdź kompletność identyfikatorów ujęć przed check_unique_frames. Dodaj osobny walidator offline zwracający brakujące, obce i powtórzone ID przed utworzeniem słownika. Użyj schematu wejścia obecnego narzędzia.

## Dozwolony zapis

- `tests/gate3/test_g12_frames.py`

## Odbiór

Komplet przechodzi. Zastąpienie jednego ID duplikatem przy tej samej liczbie obrazów ujawnia oba błędy. Uszkodzony PNG nie jest kompletnym dowodem. Bez A16 i zdjęć regionu.

Uruchom na pierwszym planie.

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gate3/test_g12_frames.py
```

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Bez importu świata, zmian ustawień, pakietów i asmdef. Sprawdź istniejące pokrycie przed dodaniem testu. Jeśli scenariusz już jest, wskaż test i wynik zamiast duplikować kod. Po każdym kroku STATUS.md i commit WIP. Wyniki przed i po oraz log w artifacts/codex-g12-dowody-s25/WYNIKI.md. Nie scalaj i nie pushuj.
