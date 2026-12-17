# B-2002 · codex-g44-b2002-s25

Odbiór offline PASS. Baza e2bbd0c2d4 nie zawiera BACKLOG-S39.md, zakres według karty.

## Porównanie WORKING_VALUE

Dla produktu P specyfikacja zawiera A 3 + 5 i B 2. Odbiór zawiera B 4, A 2, B 4.
Model bazowy próby porównuje tylko sumy (10 i 10, różnica 0). CargoFit sprawdza jedynie deklarację.
Nowa logika po Compatible wykazała brak A 6 (8 → 2) i nadwyżkę B 6 (2 → 8).
Po odbiorze A 8 i B 2 obie listy są puste. Deklaracje null i nieznany bit dają Unknown,
None daje Incompatible. Te stany pomijają odczyt danych. Pallets pozwala liczyć.

Przyjęto dodatnie liczby kartonów, brak pozycji oznacza zero, puste listy są dozwolone.
Null zamiast listy, puste lub białe ID oraz niedodatnie ilości powodują wyjątki argumentów.
Sumy Int64 są sprawdzane osobno po obu stronach dla każdej pary. Przepełnienie zgłasza OverflowException.
Obie listy są tylko do odczytu, uporządkowane według produktu i partii przez StringComparer.Ordinal.
Brak zmian źródła CargoFit, widoków, profilu i scen. Bez księgowania i reguł czasowych.

## Odtworzenie

`dotnet run --project artifacts/codex-g44-b2002-s25/proba`

SDK 10.0.404, C# 9. Projekt proba/proba.csproj kopiuje CargoFit.cs i ReceiptLotVariance.cs do obj przed kompilacją.
Brak atrap silnika i zależności Unity. Kompilacja bez błędów i ostrzeżeń.
Wejścia i asercje w proba/Program.cs. Logi [przed](baseline.log) i [po](run.log).
PASS obejmuje też kolejność, wielkość liter, niezmienność wejścia, walidację i przepełnienia.

`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py --basetemp=artifacts/codex-g44-b2002-s25/tmp`

[GIS](gis.log) 77 passed w 105,92 s.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/ReceiptLotVariance.cs i .meta
- game/Assets/_Project/Tests/EditMode/B2002Tests.cs i .meta
- artifacts/codex-g44-b2002-s25/ zawiera STATUS.md, WYNIKI.md, próbę i trzy logi.

Unity UNVERIFIED według D107. Bez visual-qa i uruchamiania NUnit. Lider sprawdza B2002Tests w zbiorczym przebiegu EditMode.
