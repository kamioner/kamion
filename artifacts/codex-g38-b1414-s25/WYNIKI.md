# B-1414 — powroty dla aktualnej naczepy

Gałąź codex-g38-b1414-s25, start febbc8e81 zawiera bazę a2b6e13f4. BackhaulIndex i CargoFit bez różnic względem bazy.

## Odtworzenie

`dotnet run --project artifacts/codex-g38-b1414-s25/proba`

SDK 10.0.404. proba/proba.csproj kopiuje BackhaulIndex.cs, CargoFit.cs i BackhaulCargoFilter.cs do obj przed kompilacją. proba/Program.cs uruchamia asercje. Brak atrap silnika, kod zależy wyłącznie od biblioteki standardowej.

## Wynik PASS

Dane prób WORKING_VALUE. Wejścia i logi w przed.log oraz po.log. Naczepa Pallets, trasa D → B. Find zwrócił [P,p,?,P]. X zablokowane i R w przeciwnym kierunku pominięte. Po filtrze 4 wpisy dają 3 różne ID. Zgodne [P], niezgodne [p] (LooseBulk), nieznane [?] (brak wymagań). Pusta trasa daje 0/0/0. Przy braku deklaracji naczepy nieznane [P,p,?]. Indeks i wymagania bez zmian.

Porównanie ordinal także dla słownika ignorującego wielkość liter. Kolejność pierwszych wystąpień zgodna z Find. Dla 86399 i 86401 sekund symulacji zgodne odpowiednio [Z] i [Z,P]. Dostępność P zmienia dostawca migawki w próbie. Kontrakty nie zawierają zegara, filtr nie ustala terminów ani zasad odblokowania.

Budżety GIS 77/77 PASS (gis.log, polecenie w STATUS.md).

## Pliki i odbiór

- game/Assets/_Project/Gameplay/BackhaulCargoFilter.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1414Tests.cs i .meta
- W katalogu raportu STATUS.md, WYNIKI.md, trzy logi oraz źródła proba wymienione powyżej.

Unity i NUnit EditMode UNVERIFIED według D107. Lider uruchamia B1414Tests w zbiorczym odbiorze fali. Bez zmian UI, scen, profilu i bez wizualnego QA. Dowody tylko w worktree zgodnie z ograniczeniem zapisu karty.
