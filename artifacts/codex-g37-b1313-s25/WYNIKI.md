# B-1313 · PASS offline
Gałąź codex-g37-b1313-s25 wystartowała z a2b6e13f4, potomka a0ccf72ae. Trzy źródła bazowe są identyczne.
Próba SDK 10.0.404 kopiuje OfferMargin, FuelQuote, RefuelVolume i OfferPairChoice do obj. Brak atrap silnika i zależności Unity.
`dotnet run --project artifacts/codex-g37-b1313-s25/proba` uruchamia proba/Program.cs przez proba/proba.csproj.

WORKING_VALUE w PLN, kolejno wypłata / koszt paliwa / wynik.
- Przed (przed.log, ee4fdb2f9) model wyliczył osobno 100/20/80 i 120/50/70.
- Po (po.log, 99fb13451) nowa minus stara daje +20/+30/−10, odwrotnie −20/−30/+10.
- Brak kosztu po dowolnej stronie pozostawia tylko zmianę wypłaty. Przy remisie +0,01/+0,01/0. Pusta lub niepełna para zwraca null. Kolejność i wartości wejść zachowane.

Budżety (budzety.log) 77 PASS w 165,07 s.
`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

Dodano game/Assets/_Project/Gameplay/OfferPairChoice.cs i game/Assets/_Project/Tests/EditMode/B1313Tests.cs wraz z .meta. Pozostałe pliki to próba, logi, STATUS.md i WYNIKI.md w katalogu zadania.
Bez integracji widoków, zmian profilu i scen. Unity i visual QA UNVERIFIED zgodnie z D107. Lider uruchamia cztery testy Game.Tests.EditMode.B1313Tests przy odbiorze fali 37.
