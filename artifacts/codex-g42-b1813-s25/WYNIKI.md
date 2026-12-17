# B-1813 · codex-g42-b1813-s25

Start e2bbd0c2d zawiera 36f0a0379. CargoFit identyczny. WIP bbbedef24 (baza), 7ad02a3 (podział), 3bc6f4bc1 (NUnit).

## Próba offline

`dotnet run --project artifacts/codex-g42-b1813-s25/proba`

SDK 10.0.404, C# 9. proba/proba.csproj kopiuje CargoFit.cs i BulkDropShares.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. proba/Program.cs zawiera asercje. Bazę odtwarza wersja próby z bbbedef24.

Dane prób w kg (WORKING_VALUE). Logi przed.log i po.log obejmują każde wejście dla trzech deklaracji. Przed zmianą CargoFit zwracał tylko ocenę dopasowania i listę braków. Wszystkie 12 ocen zachowano. Dla null (Unknown) i None (Incompatible) udziały są puste, nadwyżka nieustalona. Dla LooseBulk (Compatible) otrzymano poniższy podział.

| Dostępne | Zamówienia b, A | Przydział A, b | Nadwyżka |
|---:|---|---|---:|
|1|1, 1|1, 0|0|
|7|0, 0|0, 0|7|
|5|4, 3|2, 3|0|
|9|4, 3|3, 4|2|

PASS dla 18 954 bilansów i limitów, granicy int.MaxValue, pustej listy, błędnych danych i zachowania wejścia. Przyjęto jedno zamówienie na ID, masy int, sumy i iloczyny long. Puste ID, duplikaty ordinal i ujemne masy powodują wyjątek po pozytywnej ocenie. Wynik tylko do odczytu, uporządkowany po ID dla obu widoków.

GIS PASS, 77 testów w 71,63 s (gis.log). Komenda w STATUS.md, z PYTHONDONTWRITEBYTECODE=1.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/BulkDropShares.cs oraz .meta
- game/Assets/_Project/Tests/EditMode/B1813Tests.cs oraz .meta
- artifacts/codex-g42-b1813-s25/ zawiera próbę, trzy logi, STATUS.md i WYNIKI.md.

Unity i NUnit EditMode UNVERIFIED zgodnie z D107. Bez zmian UI, scen, profilu i konfiguracji. Bez visual-qa i build_world. Lider po integracji uwzględnia B1813Tests w zbiorczym EditMode po zajęciu slotu.
