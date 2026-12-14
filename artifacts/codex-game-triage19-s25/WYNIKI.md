# Fala 19 · plan uruchomienia

Stan gałęzi 12bb4253c, dyspozycja lidera z 14.12 o 17:20. Źródłem jest docs/owner/BACKLOG-S23.md. Wśród 44 pozycji 15 zajęła scalona fala 18 (B-401–415). Z 29 pozostałych wybrano 15, po tej fali zostaje 14. S23 nadal zawiera pracę, więc nie proponuję S24.

## Kolejność dla lidera

Najpierw uruchom B-416, B-417, B-424 i B-437, bo otwierają kolejne zadania. Pozostałe osiem kart pierwszej grupy można zlecić równolegle. Każda wymaga własnego worktree. Próby Unity według dostępnych slotów heavy.

| Start | Karta w zadania/ | Zależności i dowód w punkcie wyjścia |
|---|---|---|
| 1 | B-416 tykocin.md | B-401–403 · LapCursor, AxleResidency, BranchDemand. Most według D98 |
| 1 | B-417 odnoga.md | B-402–403 · AxleResidency i BranchDemand. Osobny komponent chroni NavStreamFollower z fali 16 |
| 1 | B-424 marza.md | B-407 · FuelQuote, D102 |
| 1 | B-437 wizyty.md | B-401 i B-404 · LapCursor i TownPassage |
| 1 | B-418 siec.md | B-404 · TownPassage oraz RegionCatalog |
| 1 | B-420 nabial.md | B-408 · DockModes oraz CompanyDirectory, D102 |
| 1 | B-432 palety.md | B-318 · ManifestLoad oraz TrailerModel.SetCargo i MassProps |
| 1 | B-433 kaluza.md | B-311 · RainTransition, GroundSurface, mapa generowana w teście |
| 1 | B-436 nazwa.md | B-404 · TownPassage, ADR 0283 |
| 1 | B-440 dach.md | B-413 · SprayTail |
| 1 | B-441 plan.md | B-414 · RouteBookmark |
| 1 | B-443 presja.md | B-402 i B-415 · AxleResidency i PortalReserve |
| 2 | B-438 oferty.md | Po scaleniu B-424 · używa OfferMargin. Panel w Gameplay, bez edycji FullMapView z B-437. ADR 0283 i D102 |
| 2 | B-442 widok.md | Po scaleniu B-437 · adapter stanu listy i PcSettingsStore |
| 2 | B-444 uchwyty.md | Po scaleniu obu B-416 i B-417 · test wspólnego przejazdu, bez edycji WorldStreamer |

Dla grupy 2 zakładaj gałęzie z wersji zawierającej wskazanych poprzedników. Każda karta może ruszyć po spełnieniu własnych zależności. B-432 i B-444 mają wyłącznie testy. Ewentualne poprawki wykrytych usterek wymagają osobnego przydziału plików.

## Poza falą

- B-419, 421, 422, 425, 431, 435 czekają na decyzje wskazane w S23. D102 nie rozstrzyga oddziałów, opakowań, cystern ani celów kariery.
- B-423 wymaga B-325. W bazie brak Gameplay/DailyStatement.cs i Input/TripClock.cs wskazanych w karcie raport.md fali 16. Przed zleceniem potwierdzić implementację raportu.
- B-426, 427, 434 pozostają do sprawdzenia pod kątem kotwicy wlewu, próbek obrysu wyjazdu i sygnału oprysku.
- B-428, 429 zostawić do koordynacji z regułami pierwszeństwa ruchu. B-430 po B-416 i uzgodnieniu przekazania pojazdu, B-439 po B-430.
- AI-03–06 dublowałyby dokładnie pliki TrafficProfiles, TrafficRoute, TrafficLane i TrafficBody oraz ich testy w codex-ruch-ai-plan-s25/zadania. Istnieje już katalog codex-traffic-03-s25. Zachować osobną kolejność 02 → 03 → 04 → 05 → 06. D103 ogranicza start do scen testowych bez importu świata, pieszych i aut zaparkowanych.

## Kontrola i dowody

Porównano listy zapisu z kart Markdown względem game/Assets/_Project, bez rozróżniania wielkości liter. Zliczono 48 wpisów i 48 różnych ścieżek (10 istniejących plików C#, 19 nowych wraz z meta). Zero przecięć z falą 16 (70 wpisów), falą 18 (60) i planem AI (50 plików C# oraz odpowiadające im meta). STATUS.md pozostaje osobny w każdym worktree. Lider przy scalaniu zachowuje wpisy wszystkich wykonawców.

Zmiany obejmują STATUS.md, zadania/*.md i ten raport. Karty w commicie fe929a798. Dowodem są listy zapisu i kryteria odbioru w kartach. Kontrola dotyczy dokumentacji. Nie uruchamiano Unity, visual-qa, build_world ani testów GIS. Brak zmian gry i pomiarów wydajności. Nie wykonano push ani scalania.
