# B-1603 — codex-g40-b1603-s25

Baza 56bd151e3, zakres z karty w zleceniu (brak BACKLOG-S35). PASS offline.
Zmienione pliki w game/Assets/_Project to Gameplay/PalletFloorBounds.cs i Tests/EditMode/B1603Tests.cs oraz oba nowe .meta. GUID sprawdzone w Assets.
W katalogu zadania są STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj i trzy logi.

## Odtworzenie
`dotnet run --project artifacts/codex-g40-b1603-s25/proba`

SDK 10.0.404, checked. MSBuild kopiuje rzeczywiste CargoFit.cs i PalletFloorBounds.cs do obj przed kompilacją. Brak atrap i zależności silnika. before.log pochodzi z kroku c3c3a646b, after.log powtarza bazę i sprawdza nową logikę.

## WORKING_VALUE
Podłoga 100 × 200 mm. Przed zmianą CargoFit zwracał tylko werdykt i brakujące cechy, bez pomiarów. Po zmianie null daje Unknown, None daje Incompatible (oba bez wpisów), Pallets daje Compatible i 4 wpisy. Werdykt dotyczy deklaracji. Początek w lewym tylnym narożniku.

|ID|x,y,w,głębokość mm|lewa,prawa,tył,przód mm|
|---|---|---|
|A|-3,-7,40,60|3,0,7,0|
|B|60,140,40,60|0,0,0,0|
|C|60,140,60,40|0,20,0,0|
|D|80,190,40,60|0,20,0,50|

Dodatkowo PASS dla niezmienności wejścia, nieznanej flagi, pierwszeństwa deklaracji, skrajnych int (2147483648 i 4294967293 mm). Przyjęto dokładne porównanie ID Ordinal. Dla Compatible brak listy, puste lub powtórzone ID i niedodatnie wymiary powodują ArgumentException lub wyjątek pochodny. Wynik tylko do odczytu dla obu skórek, bez zmian UI i profilu.

## Budżety i odbiór
gis.log — 77 passed in 96.68s. Komenda wgpy.cmd w STATUS.md.
Unity UNVERIFIED według D107. Bez renderów i build_world. Lider uruchamia Game.Tests.EditMode.B1603Tests w zbiorczym odbiorze fali.
