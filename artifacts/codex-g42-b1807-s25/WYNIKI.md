# B-1807 · Kiedy zakończy się zasyp?

Gałąź codex-g42-b1807-s25, baza 36f0a0379. Brak BACKLOG-S37.md w bazie, zakres według karty.

## Odtworzenie

`dotnet run --project artifacts/codex-g42-b1807-s25/proba`

SDK 10.0.404, wynik PASS 25 w [po.log](po.log). Projekt proba/proba.csproj kopiuje CargoFit.cs i BulkFillClock.cs do obj przed kompilacją. Asercje w proba/Program.cs. Bez atrap silnika i zależności Unity. [przed.log](przed.log) pochodzi z próby d3946841d z samym CargoFit.Check, który przyjmuje tylko cechy. Okna i cel zapisano wtedy jako kontekst.

## Porównanie WORKING_VALUE

Okna w sekundach symulacji [2,5) 2 kg/s, [5,7) 0 kg/s, [10,12) 4 kg/s. W przerwie [7,10) masa pozostaje równa 6 kg.

| Deklaracja | Cel kg | Przed | Po |
|---|---:|---|---|
| null | 6, 11, 17 | Unknown | Unknown |
| None | 6, 11, 17 | Incompatible | Incompatible |
| LooseBulk | 6 | Compatible | Complete, 5 s |
| LooseBulk | 11 | Compatible | Complete, 12 s |
| LooseBulk | 17 | Compatible | Incomplete, brak 3 kg |

Przyjęto całkowite kg, kg/s i sekundy typu long, dodatni cel i początkową masę zero. Wynik podaje absolutną sekundę symulacji. Puste okna jako lista oznaczają brak zasypu. Pojedynczy przedział musi mieć dodatnią długość. Zegar odrzuca złą kolejność, nakładanie i wartości ujemne. Dzielenie z zaokrągleniem w górę poprzedza mnożenie, więc nawet maksymalna wydajność i długość okna nie przepełniają wyniku.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/BulkFillClock.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1807Tests.cs i .meta
- W katalogu raportu STATUS.md, WYNIKI.md, oba logi i źródła próby wymienione powyżej.

Oba GUID występują po jednym razie w śledzonych .meta. Wspólny wynik dla obu skórek bez podłączania UI. Bez zmian CargoFit, zapisu i scen. Unity **UNVERIFIED** zgodnie z D107. Nie uruchamiano visual-qa ani testów GIS. Lider uruchamia pięć testów B1807Tests przy zbiorczym odbiorze EditMode fali 42.
