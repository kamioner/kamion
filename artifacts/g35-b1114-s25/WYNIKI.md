# B-1114 · odbiór offline PASS

Gałąź codex-g35-b1114-s25 startowała z 630693abc. Względem c250c424d źródła wyceny są identyczne.
Zgodnie z ograniczeniem zapisu karty dowody pozostają w artifacts/g35-b1114-s25 w worktree.

## Próba WORKING_VALUE
`dotnet run --project artifacts/g35-b1114-s25/proba` (SDK 10.0.404).
Proba w plikach proba/Program.cs i proba/proba.csproj kopiuje do obj rzeczywiste OfferMargin, FuelQuote, RefuelVolume oraz po zmianie OfferBreakEvenList. Brak atrap i zależności silnika.

[Przed](przed.txt) model zwracał osobne niedobory PLN dla A/z, A/y, B/x, A/c, B/b, A/a kolejno 0,01 / 0 / brak / 0 / 10 / brak.
[Po](po.txt) na tych samych wejściach przeszły 3 asercje kolejności i wartości.

| Grupa | Warianty w kolejności wejścia |
|---|---|
| Pokrywają koszt | A/y (+1 PLN), A/c (0 PLN) |
| Deficyt | A/z (brakuje 0,01 PLN), B/b (brakuje 10 PLN) |
| Bez wyceny | B/x, A/a |

[Budżety](budzety.txt) 77 testów przeszło w 172,42 s.
`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

## Zakres i odbiór
Dodano game/Assets/_Project/Gameplay/OfferBreakEvenList.cs oraz game/Assets/_Project/Tests/EditMode/B1114Tests.cs wraz z plikami .meta. Oba GUID sprawdzone w Assets.
Wynik dla obu skórek korzysta wyłącznie z FuelShortfallPln i identyfikatorów. Bez zmian UI, scen, profilu i danych.
Unity i NUnit EditMode UNVERIFIED zgodnie z D107. Lider uruchamia B1114Tests przy zbiorczym odbiorze fali. Bez zmian wizualnych i renderów.
