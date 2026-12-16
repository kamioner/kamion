# B-1409 · codex-g38-b1409-s25

Start febbc8e81 zawiera a2b6e13f4. Próba .NET SDK 10.0.404 PASS.
`dotnet run --project artifacts/codex-g38-b1409-s25/proba`
MSBuild kopiuje FuelQuote.cs, RefuelVolume.cs i FuelDetourLimit.cs do obj. Bez atrap silnika i zależności Unity.

WORKING_VALUE · bak 50 l, stan 40 l, żądanie 20 l, rezerwa 5 l, cena 6,12345 PLN/l.
Przed (przed.txt) dla każdej trasy dolano 10 l do 50 l za 61,23450 PLN. Model bazowy nie podaje limitu.
Po (po.txt) objętość i koszt bez zmian. Trasa 42 l daje 3 l na objazd, 45 l daje 0 l przy pokrytym planie, 46 l daje 0 l i deficyt 1 l.
Brak ceny daje null. Sprawdzono pełny bak, precyzję i błędne wejścia. Model liczy pojedynczy plan. Przy remisie próba mapuje plany w kolejności wejścia i porównuje wejście z kopią.
GIS przez wgpy.cmd (zestawy w STATUS.md, dodatkowo --basetemp=artifacts/codex-g38-b1409-s25/tmp) 77 PASS w 151,44 s (gis.txt).

Dodano game/Assets/_Project/Gameplay/FuelDetourLimit.cs i game/Assets/_Project/Tests/EditMode/B1409Tests.cs z .meta.
Dowody w tym katalogu obejmują STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj, przed.txt, po.txt i gis.txt.
Bez zmian UI, scen, danych ani profilu. Unity i visual-qa UNVERIFIED (D107). Lider uruchamia B1409Tests w zbiorczym EditMode.
