# B-1511 · Kontrola przyjazdu

Baza febbc8e81 nie zawierała BACKLOG-S34. Zakres pochodzi z karty. Wynik Game.Gameplay.GateArrivalCheck.Compare jest wspólny dla obu skórek. Metoda tylko czyta punkty. Brak planu lub odczytu daje Unknown. Katalog waliduje klucze przy tworzeniu wpisu. Nieudane TryCreate, także dla klucza ze spacją na początku, daje null.

## Odtworzenie w katalogu worktree

```powershell
dotnet run --project artifacts/codex-g39-b1511-s25/proba -- --baseline
dotnet run --project artifacts/codex-g39-b1511-s25/proba
```

SDK 10.0.404. Projekt kopiuje do obj rzeczywiste pliki GateWaypoint, CompanyDirectory, DeliveryReceipt, DeliveryLedger i GateArrivalCheck. Bez atrap silnika i bez operacji na profilu. Próba kończy się błędem przy rozbieżności nowej logiki z oczekiwaniem.

## Dowody

[Przed](przed.log) 7/10, [po](po.log) 10/10 (WORKING_VALUE). Wejścia syntetyczne mają format region/firma/brama. Znak minus oznacza brak punktu. Plan ma east=0, north i height obu punktów wynoszą 0. Model pomocniczy sprawdzał tylko GateId i braki. To założenie porównawcze, nie pomiar działającej gry. Powtórzenie bazowe dało identyczny log.

| Odczyt dla R/C/G | Przed | Po |
|---|---|---|
| r/c/g | WrongGate | WrongRegion |
| R/c/G | Match | WrongCompany |
| R/c/g | WrongGate | WrongCompany |

Pozostałe wyniki bez zmian, w tym Match po przesunięciu współrzędnej i Unknown przy braku odczytu.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/GateArrivalCheck.cs oraz .meta
- game/Assets/_Project/Tests/EditMode/B1511Tests.cs oraz .meta
- W tym katalogu proba/Program.cs, proba/proba.csproj, przed.log, po.log, STATUS.md i WYNIKI.md.

Oba GUID-y występują po jednym razie w indeksie. Unity i NUnit EditMode UNVERIFIED zgodnie z D107. Lider uruchamia B1511Tests przy odbiorze fali 39. Bez integracji widoków, zmian scen, pomiarów wizualnych i uruchamiania testów GIS. Próba sprawdza tożsamość zgłoszonego punktu, nie fizyczny dojazd.
