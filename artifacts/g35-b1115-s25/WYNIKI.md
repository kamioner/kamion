# B-1115 — liderzy wyniku na godzinę jazdy

Gałąź codex-g35-b1115-s25, start 630693abc. Wskazana baza c250c424d jest przodkiem, TripNetSummary.cs bez różnic. Zapis zgodnie ze szczegółową kartą w artifacts/g35-b1115-s25/.

## Wyniki offline

`dotnet run --project artifacts/g35-b1115-s25/proba` — SDK 10.0.404, 4/4 PASS. [Przed](przed.log) i [po](po.log) zawierają te same kwoty, sekundy i stawki. Dane prób to WORKING_VALUE. Model bazowy podawał stawki poszczególnych klientów. Nowy wynik dla obu skórek powstaje przez `new ClientRateLeaders(report.Clients)` dla jednej firmy.

| Próba | Przed, PLN/h | Po, maksimum PLN/h | Liderzy | Bez czasu |
|---|---|---|---|---|
| Remis | b −5, a null, Z −5, c −6 | −5 | Z, b | a |
| Braki | a null, Z null | null | ∅ | Z, a |
| Precyzja | a 1,001, b 1,002 | 1,002 | b | ∅ |
| Pusta mapa | ∅ | null | ∅ | ∅ |

Obie listy są tylko do odczytu, w kolejności StringComparer.Ordinal. Porównanie korzysta wyłącznie z Total.PlnPerHour.

## Pliki i zakres próby

- game/Assets/_Project/Gameplay/ClientRateLeaders.cs oraz .meta
- game/Assets/_Project/Tests/EditMode/B1115Tests.cs oraz .meta
- W katalogu raportu znajdują się STATUS.md, WYNIKI.md, przed.log, po.log, budzety.log i proba/{proba.csproj,Program.cs,Stubs.cs}.

MSBuild kopiuje TripNetSummary.cs z rzeczywistym ClientDrivingEarnings.Total oraz ClientRateLeaders.cs do obj. Próba tworzy Total w tym samym zestawie, a NUnit korzysta z refleksji ze względu na konstruktor internal. Bez atrap Unity. Stubs.cs zastępuje wyłącznie zależności nieużywanego TripNetSummary (DeliveryReceipt, FuelLedger.Snapshot, EconomySettings). Ich wywołanie zgłosi wyjątek. Próba obejmuje ranking gotowych sum, poza zakresem pozostają naliczanie kosztów i zapis profilu.

`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` — [77 testów przeszło w 142,50 s](budzety.log).

Kontrola GUID w game/Assets wykazała po jednym wystąpieniu. Bez zmian UI, scen i źródła danych. Unity i visual-qa UNVERIFIED zgodnie z D107. Lider uruchamia B1115Tests w zbiorczym odbiorze EditMode fali 35.
