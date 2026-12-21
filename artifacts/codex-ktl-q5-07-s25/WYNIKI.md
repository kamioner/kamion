# codex-ktl-q5-07-s25

Generator cb766fa0ad. Odbiór offline pozytywny, Unity otwarte. Właścicielem brzegu jest scena. Z ośmiu High GLB biorę górne wierzchołki terrain_lod2 co 4 m i interpoluję liniowo do węzłów KTL. Korekta wygasa na 16 m (WORKING_VALUE). Wymagane kompletne GLB scen w derived. Brak zmian archiwum i danych wspólnych.

Pionowe przecięcia trójkątów offline ±0,05 m (EPSG:2180), po 1024 pary. DW678 przy E 760888 N 580863 scena 116,08625 m, KTL 115,81475 → 116,07475 m. Maksimum różnicy 0,27150 → 0,01288 m, powyżej 5 cm 141 → 0. Knyszyn-w, zachodni brzeg przy podlaskie-090-108, maksimum 0,31897 → 0,01362 m, powyżej 5 cm 37 → 0. Tylko teren, bez kolizji dróg. Porównanie DW678 przed z retest/final/seams/edge-1.csv daje maksymalny błąd 0,51 mm po zaokrągleniu w górę. Obejrzane High clear i overcast przed pokazują ostrą granicę materiałów. Wygląd po UNVERIFIED.

probe.log, podlaskie-*.csv i tests.log w katalogu dowodów. 83 testy przeszły, w tym 6 szwu. Odtworzenie w PowerShell z lz4 w środowisku wgpy lub lokalnym deps

    $env:PYTHONPATH="tools/worldgen;artifacts/codex-ktl-q5-07-s25/deps"
    scripts/cli-jobs/wgpy.cmd artifacts/codex-ktl-q5-07-s25/probe.py

candidate zawiera manifest i dwie kopie QA z nową sekcją 4 z mozaiki NMT, zachowaną maską zagęszczenia i zmienionym hashem źródła. Pozostałe sekcje sprawdzone bajtowo po dekodowaniu. Do pełnej trasy użyć prywatnej kopii zestawu odbiorowego z tymi dwoma plikami i odpowiadającymi wpisami manifestu. Do wydania ponowić pełny eksport.

Lider integruje fabrykę 36d11241af i odbiór z pasami NMT, których brakuje na gałęzi. Po sprawdzeniu PHONE_RUN i zajęciu heavy powtórzyć raycast PhysX, przejazd ciężarówki oraz High clear i overcast na obu stykach. Bez tej integracji nie uruchamiałem Unity.
