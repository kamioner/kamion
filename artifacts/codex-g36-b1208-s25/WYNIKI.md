# B-1208 • codex-g36-b1208-s25

Start a0ccf72ae zawiera 630693abc. Wobec braku BACKLOG-S31.md zastosowano zakres wiadomości.
Wszystkie dane prób to WORKING_VALUE. Wejście i wynik OfferMargin zapisano w [przed.log](przed.log), powtórzenie z OfferTradeoff w [po.log](po.log).

|ID|Paliwo PLN przed|Wynik PLN przed|Lepsze ID po|
|---|---:|---:|---|
|A|4|6|brak|
|B|4|5|A, D|
|C|5|8|brak|
|D|4|6|brak|
|E|brak|brak|osobno w Unpriced|

Baza podaje kwoty bez porównania. Po zmianie kwoty identyczne, dwie przewagi. A i D remisują. C ma wyższy wynik i droższe paliwo. Dodatkowo X(5,−2) → Z,Y, Z(4,−2) → Y, Y(3,−1) → brak. Pusta lista daje dwie puste kolekcje.
Wejście wymaga unikalnych ID wariantów. Wynik tylko do odczytu zachowuje kolejność alternatyw. Porównanie parami O(n²), bez zaokrąglania.

## Odtworzenie z katalogu worktree

`dotnet run --project artifacts/codex-g36-b1208-s25/proba` — SDK 10.0.404, PASS. Projekt kopiuje do obj rzeczywiste OfferTradeoff, OfferMargin, FuelQuote i RefuelVolume. Bez atrap silnika i zależności Unity.
`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider --basetemp=artifacts/codex-g36-b1208-s25/tmp tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` — [77 zaliczonych](budzet.log).

## Pliki i odbiór

- game/Assets/_Project/Gameplay/OfferTradeoff.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1208Tests.cs i .meta
- W katalogu raportu proba/Program.cs, proba/proba.csproj, STATUS.md, WYNIKI.md oraz trzy logi.

Unity **UNVERIFIED** (D107). Lider uruchamia trzy testy B1208Tests w zbiorczym EditMode. Bez zmian UI, scen, profilu i źródła wycen. Bez visual-qa i buildów.
