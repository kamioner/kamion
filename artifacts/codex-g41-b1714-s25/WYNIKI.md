# B-1714 · codex-g41-b1714-s25

Start 36f0a0379 zawiera 56bd151e3. Wynik wspólny dla obu widoków, bez podłączania UI i zmian CargoFit.

## Próba WORKING_VALUE

Uruchom `dotnet run --project artifacts/codex-g41-b1714-s25/proba`. SDK 10.0.404 kopiuje CargoFit.cs i ChillHandoverDelta.cs do obj przed kompilacją z kontrolą przepełnień. Bez atrap silnika i zależności Unity. Logi przed.txt i po.txt. Przed zmianą CargoFit oceniał wyłącznie wyposażenie.

Przekazanie w 100 s, maksymalny odstęp 5 s, tolerancja 3 dziesiąte °C. Krotki zawierają sekundę, wyłączny koniec ważności i temperaturę w dziesiątych °C. B ma (95,101,-20). A ma przyszły (101,110,50) i wpis z tabeli.

|Deklaracja|Drugi wpis A|Przed|Po|
|---|---|---|---|
|null|(100,101,-17)|Unknown|Unknown|
|None|(100,101,-17)|Incompatible|Incompatible|
|Refrigeration|(100,101,-17)|Compatible|Match, 5 s i 0,3 °C|
|Refrigeration|(99,100,-17)|Compatible|MissingPair|

28/28 asercji .NET. Odstęp ponad limit daje GapExceeded bez delty. Ważność każdego odczytu pochodzi z wejścia [pomiar, koniec). Przy remisie najnowszych ważnych odczytów sprzeczne temperatury dają InvalidInput, identyczne zachowują dłuższą ważność. Pusta lista oznacza brak pomiarów, null oznacza błąd danych przy zgodnym wyposażeniu. Wejścia pozostają w pierwotnej kolejności.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/ChillHandoverDelta.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1714Tests.cs i .meta
- W katalogu raportu STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj, przed.txt, po.txt i budzety.txt.

Cztery zestawy GIS przez wgpy.cmd przeszły 77/77 w 71,30 s. Komenda w STATUS.md. Unity UNVERIFIED według D107. Lider uruchamia 7 testów B1714Tests w zbiorczym EditMode fali 41. Bez zmian wizualnych, renderów i buildów.
