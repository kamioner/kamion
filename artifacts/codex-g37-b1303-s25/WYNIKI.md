# B-1303 • codex-g37-b1303-s25

Baza a0ccf72ae bez BACKLOG-S32.md. Zakres według karty. Nowe pliki pod game/Assets/_Project to Gameplay/RollingEarningsPeak.cs i Tests/EditMode/B1303Tests.cs wraz z .meta. W katalogu raportu są STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj i trzy logi.

## Odtworzenie

`dotnet run --project artifacts/codex-g37-b1303-s25/proba`

SDK 10.0.404 kopiuje do obj rzeczywiste CashReconciliation, CompanyDaySeries i RollingEarningsPeak. Bez atrap silnika. Przed zmianą (41de57b2b, przed.log) model przeliczał każde okno osobno. Po zmianie (po.log) porównano ten sam model z Find na tych samych wejściach. Dane prób WORKING_VALUE, dni liczone od 0, granice włącznie.

| Dni | Długość | Model przed | Find po |
|---|---:|---|---|
|0,1,2 (−5,−2,−1 PLN)|2|1–2 −3 PLN|1–2 −3 PLN|
|0,2|2|brak|brak|
|puste|2|brak|brak|
|3,4,6,7|2|3–4 3,03 PLN|3–4 3,03 PLN|
|0,1,2|1|2 −1 PLN|2 −1 PLN|
|0,1|3|brak|brak|
|0,1,3,4|2|3–4 3,03 PLN|3–4 3,03 PLN|

7/7 zgodnych bez mutacji. Dla 0 i −1 ArgumentOutOfRangeException. Find czyta serię w podanej kolejności, przerwa resetuje sumę decimal. O(n) czasu dla indeksowania O(1), O(1) dodatkowej pamięci. Wynik null przy braku pełnego okna. Bez integracji widoków.

`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

budzet.log — 77 passed in 178.10s. Unity UNVERIFIED według D107. Bez visual-qa i build_world. Lider uruchamia B1303Tests w zbiorczym EditMode fali 37.
