# B-1708 · wynik offline

Gałąź codex-g41-b1708-s25, start 36f0a0379 zawiera 56bd151e3.
Dane prób WORKING_VALUE. Wejście w przed.log i po.log, pasmo domknięte [20,50] w dziesiątych °C.
Przed zmianą CargoFit.Check zwracał tylko kwalifikację i brakujące cechy. Dla null, None i Refrigeration odpowiednio Unknown, Incompatible i Compatible. Brak miary czasu alarmu.
Po zmianie kwalifikacje identyczne. Dwie pierwsze bez analizy i bez najdłuższego alarmu.
Dla Refrigeration poniżej [0,4), powyżej [4,12) i [13,21), powyżej [22,23), poniżej [24,25).
Wygrywa [4,12) z czasem 8 s. Luka rozdziela remisujące alarmy. Obie granice są w normie.

## Odtworzenie

```powershell
dotnet run --project artifacts/codex-g41-b1708-s25/proba
$env:PYTHONDONTWRITEBYTECODE='1'
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider --basetemp=artifacts/codex-g41-b1708-s25/tmp tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

SDK 10.0.404, PASS w po.log. proba/proba.csproj kopiuje rzeczywiste CargoFit.cs i ChillExcursionRuns.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. proba/Program.cs sprawdza też brak mutacji, puste dane, błędy i long.MaxValue. gis.log zawiera 77 passed.
Przyjęto nieujemny czas symulacji long. Niepoprawne dane po Compatible powodują wyjątki ArgumentException lub pochodne. Czas liczony przez checked z końców odcinka.

## Zakres odbioru

- game/Assets/_Project/Gameplay/ChillExcursionRuns.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1708Tests.cs i .meta
- artifacts/codex-g41-b1708-s25/ zawiera powyższą próbę, logi, STATUS.md i WYNIKI.md.

Unity i NUnit EditMode UNVERIFIED zgodnie z D107. Lider uruchamia B1708Tests przy odbiorze fali 41. Bez integracji widoków, zmian scen, profilu i kontroli wizualnej.
