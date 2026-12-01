# Etap 1 — zlecenia przewozu
Gałąź `codex-jobs-etap1-s25`. Kod i testy w `421f600ea`.
Definicje 0 → 3. Aktywne oferty 0 → 0. DW669: palety z magazynu Bacieczki do zakładu przy węźle Wiadukt. S8/DW671: materiały z bazy C na południowy brzeg Narwi i powrotny przewóz palet przez Jeżewo.
Oferta wymaga odebranych placów, podpiętej naczepy z właściwym presetem, obecności kierowcy w punkcie odbioru, 14 scen etapu i scen całego korytarza w wybranym wariancie buildu. Wybór celu na pełnej mapie sprawdza legalność całej trasy.
Na grafie Tykocina przejazd w obu kierunkach dopuszczony przy 3,70 m i 12,00 t. Odrzucony przy 3,71 m lub 12,01 t. Limit 12 t jest WORKING_VALUE według ADR 0307. Wysokość obecnego zestawu pochodzi ze stałej GPS.
Dowody: gis.log (63/63), editmode-20261201-073757.xml (10/10), playmode-20261201-074031.xml (10/10, w tym ponowne planowanie po wzroście masy). Testy Unity Win64 pod slotem heavy.
Pliki danych i decyzji: cargo_trips.authored.json + .meta, docs/adr/DRAFT-etap1-zlecenia.md, STATUS.md.
Kod: RoutePlanner.cs, NavTrip.cs, NavigationService.cs, NavStreamFollower.cs, FullMapView.cs. Testy: NavRestriction0307Tests.cs, NavTripTests.cs.
Otwarte: pomiar placów i kierunkowych szwów, odbiór przejazdu zestawem w playerze, niezależne review i VQA High clear/overcast przed i po. Unity w zleceniu ograniczono do testów. PNG i build playera nie powstały.
Następny krok lidera: `git show 421f600ea`. Po imporcie kafli odebrać place (w Tykocinie wyjazd bez cofania na DW671), wpisać pomiary do definicji, wykonać VQA i dopiero wtedy zatwierdzić surveyAccepted dla sprawdzonej oferty.
