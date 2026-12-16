# B-1401 — odbiór offline

**Nie.** Naczepa paletowa obsłuży wyjazd. Ładunek powrotny wymaga dodatkowo chłodzenia.

Dane WORKING_VALUE na bazie a2b6e13f4 pochodzą z karty zadania. W bazie brak BACKLOG-S33.md.

| Próba | Wyjazd Pallets | Powrót Pallets + Refrigeration | Cały kurs |
|---|---|---|---|
| Przed, CargoFit.Check × 2 | Compatible, 0 braków | Incompatible, 1 brak (Refrigeration) | brak wspólnego wyniku |
| Po, TrailerRoundTrip.Check | Compatible, 0 braków | Incompatible, 1 brak (Refrigeration) | Incompatible |

Deklaracja w obu próbach to Pallets. Logi [przed](przed.log) i [po](po.log).

Z katalogu worktree uruchom:

    dotnet run --project artifacts/codex-g38-b1401-s25/proba

SDK 10.0.404 skompilował kopie CargoFit.cs i TrailerRoundTrip.cs w obj próby. Oba używają wyłącznie biblioteki standardowej. Bez atrap silnika.

PASS dla 1331 kombinacji WORKING_VALUE. Dla każdej pozycji sprawdzono wszystkie znane zestawy, w tym None, oraz null, bit spoza kontraktu i jego połączenie z Pallets. Odmowa wygrywa z Unknown w obu kolejnościach. Remis zachowuje kolejność wyjazd–powrót. Porównano statusy i uporządkowane listy braków z CargoFit. Argumenty są wartościami przekazywanymi przez kopię. Tablica danych pozostała zgodna z kopią sprzed próby.

## Nowe pliki

- game/Assets/_Project/Gameplay/TrailerRoundTrip.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1401Tests.cs i .meta
- artifacts/codex-g38-b1401-s25/ zawiera STATUS.md, WYNIKI.md, przed.log, po.log, proba/Program.cs i proba/proba.csproj.

Unity **UNVERIFIED** zgodnie z D107. Lider uruchomi B1401Tests w zbiorczym EditMode. Bez zmian UI, scen, profilu i generatorów. Nie uruchamiano visual-qa, build_world ani budżetów GIS.
