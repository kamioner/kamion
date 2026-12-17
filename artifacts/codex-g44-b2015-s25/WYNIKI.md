# B-2015 · Podpis odbioru

PASS offline na codex-g44-b2015-s25. Start b887c95397 zawiera e2bbd0c2d4, bez różnic w CargoFit.cs.

## Odtworzenie

`dotnet run --project artifacts/codex-g44-b2015-s25/proba`

SDK 10.0.404. proba/proba.csproj kopiuje rzeczywiste CargoFit.cs i ReceiptHandoverGate.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. Włączona kontrola przepełnień. Zbiory wykrywają powtórzenia bez sumowania liczników. Bramka nie oblicza czasu ani kwot.

## Porównanie

Dane i liczby scenariuszy WORKING_VALUE. Wejścia oraz oczekiwania w proba/Program.cs. Log bazowy [przed.log](przed.log) zapisano przed implementacją. [po.log](po.log) zawiera wyniki i decyzje dla tych samych wejść. CargoFit bada tylko zgodność wyposażenia, więc bazowa zgoda na podpis jest nieokreślona.

| Próba | CargoFit przed i po | Podpis po | Blokady protokołu |
|---|---|---|---|
| null | Unknown | nie | pominięto ocenę |
| None | Incompatible | nie | pominięto ocenę |
| sprzeczność A | Compatible | nie | dwa wyniki A, brak wpisu B |
| powody puste | Compatible | nie | brak powodów A i B |
| przyjęcie, odmowa i brak z dokumentacją | Compatible | tak | brak blokad |
| pusty plan | Compatible | nie | pusty plan, obce X, brak powodu X |
| powtórzenia i błędny wynik | Compatible | nie | duplikat A w planie i wynikach, błędny kod i brak ważnego wyniku a, obce x |

7/7 zgodnych z oczekiwaniami. Z 5 zgodnych sprzętowo 1 do podpisu. Dodatkowe asercje obejmują odwrócenie wpisów, kontrolę kolejności wejścia, null list, niepoprawne ID i domyślny wpis. Przyjęto jedną blokadę na parę ID i kod, kolejno według StringComparer.Ordinal i kodu. Pusty lub biały powód jest nieważny. Jawny brak z powodem jest wynikiem. Nieobecny wpis blokuje podpis.

## Pliki i odbiór

W game/Assets/_Project dodano Gameplay/ReceiptHandoverGate.cs i Tests/EditMode/B2015Tests.cs z osobnymi .meta. Pozostałe pliki to próba, logi, STATUS.md i WYNIKI.md w katalogu zadania.

`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider --basetemp=artifacts/codex-g44-b2015-s25/tmp tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

[gis.log](gis.log) potwierdza 77 zaliczonych testów. Unity UNVERIFIED według D107. Lider uruchamia B2015Tests w zbiorczym EditMode fali 44. Bez zmian UI, stanu gry, renderów i buildów. Dowody wyłącznie w worktree zgodnie z kartą.
