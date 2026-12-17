# B-2102 · Czy zdążę na przeładunek?

Gałąź codex-g45-b2102-s25. Model d1855a39c, testy cb142cbf1.
Karta pozostawiła $p i $q. Przyjęto Gameplay/DockTransferCutoff.cs i Tests/EditMode/B2102Tests.cs pod game/Assets/_Project wraz z .meta. BACKLOG-S40.md nieobecny.

CargoFit wcześniej podawał tylko zgodność. Evaluate zwraca też zapas ze znakiem i pierwszą fazę z końcem ściśle po odjeździe. WORKING_VALUE dla wszystkich prób. Fazy po 5 min, poza wskazanymi w logu.

| Przyjazd | Odjazd | declared | CargoFit | Model | Zapas min | Pierwsza |
|---|---|---|---|---|---|---|
|100|115|Pallets|Compatible|Calculated|0|None|
|100|114|Pallets|Compatible|Calculated|-1|Load|
|1435|1455|Pallets|Compatible|Calculated|+5|None|
|100|110|Pallets|Compatible|Calculated|-5|Load|
|100|105|Pallets|Compatible|Calculated|-10|Transfer|
|100|104|Pallets|Compatible|Calculated|-11|Unload|
|100|115|null|Unknown|Unknown|brak|None|
|100|115|None|Incompatible|Incompatible|brak|None|

[Log wszystkich wejść i wyników](dotnet.log) zawiera kolejno przyjazd, odjazd, rozładunek, przeniesienie, załadunek, deklarację, wynik CargoFit, stan modelu, zapas i fazę.
20/20 prób PASS. Każda porównuje stan, zapas i fazę. Pierwsza próba ujawniła błędne oczekiwanie Transfer dla odjazdu 110. Skorygowano na Load i dodano odjazd 105.
Uwzględniono też nieznaną flagę, zerowe czasy, odjazd przed przyjazdem, pięć ujemnych pól osobno i granice long dla każdej fazy. Przyjęto nieujemne minuty od epoki. CargoFit ma pierwszeństwo. Bez porównań ID, bo wejście dotyczy jednego przeładunku i nie zawiera ID.

Bez atrap. Kopie obu źródeł zgodne SHA-256 z Assets. SDK 10.0.404, kontrola przepełnień włączona.
Powtórzenie z katalogu worktree przez `dotnet run --project artifacts/codex-g45-b2102-s25/proba`.
[GIS](gis.log) przez wgpy.cmd, 77 zaliczonych w 70,68 s (budget_0221, typology_0238, world_v31, hero_bridge).

Unity UNVERIFIED według D107. Lider uruchamia B2102Tests w zbiorczym EditMode. Bez zmian UI, ekonomii, buildów i renderów.
