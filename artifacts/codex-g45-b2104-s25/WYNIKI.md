# B-2104 · Zajętość bufora

Gałąź codex-g45-b2104-s25. W karcie pozostały $p i $q, więc według układu B1913 dodano Gameplay/DockTransferBuffer.cs i Tests/EditMode/B2104Tests.cs oraz oba .meta pod game/Assets/_Project. BACKLOG-S40 nieobecny.

## Próba WORKING_VALUE

Limit 5. Partie w kolejności wejścia D [8,9) 6 palet, B [2,4) 1, C [4,6) 2, A [0,10) 5. Minuty symulacji od wspólnej epoki.
Przed zmianą CargoFit podawał wyłącznie zgodność. Dla null zachowano Unknown, dla None Incompatible, w obu przypadkach bez szczytu i okresu. Pallets daje Compatible. Model łączy [2,4) i [4,6) w [2,6). Drugi okres [8,9) daje szczyt 11. Wynik zwraca tylko pierwszy okres.

## Weryfikacja

- dotnet run --project artifacts/codex-g45-b2104-s25/proba — SDK 10.0.404, C# 9, 27/27 asercji w proba.log. Kopie modelu i CargoFit zgodne bajtowo. Bez atrap gry. Verify zastępuje asercje NUnit wyłącznie w próbie konsolowej.
- 5 metod EditMode obejmuje też zamianę 5 na 5 w minucie 3 bez przekroczenia, pusty bufor, kolejność i brak sortowania wejścia, A/a, nieznaną flagę, 4294967294 palety, long.MaxValue i błędne dane.
- wgpy.cmd, cztery zestawy GIS z karty, 77/77 w budget.log. Komenda w STATUS.md.
- Przyjęto nieujemne minuty i pojemność, dodatnią liczbę palet oraz unikalne niepuste ID według Ordinal. Dla Compatible błędne wejście zgłasza ArgumentException lub klasę pochodną. Sumy long w checked. Pozostałe werdykty pomijają walidację harmonogramu.
- Unity i NUnit EditMode UNVERIFIED według D107. Bez zmian UI, ekonomii i scen, bez visual-qa. Lider powinien objąć Game.Tests.EditMode.B2104Tests odbiorem fali.
