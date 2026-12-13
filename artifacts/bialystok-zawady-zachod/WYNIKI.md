# Zawady Zachód — kafel 15

**Świat wygenerowany offline. Odbiór integracyjny otwarty.** Gałąź tile-bialystok-zawady-zachod-s25. Scalenie main do gałęzi w b30e9512d. Wspólny pin 2025 zgodny z WIP. Bez zmian katalogów wspólnych po stronie wykonawcy.

## Wynik i pomiary

| Kontrola | Przed | Po |
|---|---|---|
| Region | WIP 113 węzłów, 110 krawędzi, 502 budynki | ten sam graf i zabudowa, 6/6 SHA zgodnych z build_manifest |
| NMT i ORTO | 14 wejść, 551 169 748 B | 2049² i 8192², bez braków, bbox i kotwica w ADR 0375 |
| Świat | brak eksportu w WIP | 64 High (515 436 788 B), 64 Low (222 969 000 B), tylko chunk GLB |
| Trasa | końce autorskie | 27 węzłów, 1073 punkty, 2145,5 m wg route_obstacles |
| Zapory | 1 para, odległość 0 m, kąt 27° | 0 par po world_edge.authored.json |
| Przeszkody | brak pomiaru | 0 koliderów, 0 wizualnych, 1 próbka bez podłoża |

Generator build_region 32,12 s, check-route 2,35 s, build_world 758,82 s, export-route 7,76 s. SHA256.txt podaje bajty i sumy produktów. W generated/streetscape_qa.json dla 14 kamer maksima High 1 320 799 i Low 423 303 w route_s0460. Zero przekroczeń górnych hipotez docs/06 (2 mln i 600 tys.), jedna kamera ponad dolne 400 tys. Low. Estymacja bez occlusion culling, pomiar GPU oczekuje.

## Przejazd

- Maczka 4 drogi, 0 na trasie, 0 FAIL i UWAGA. Lodowa przechodzi z S na W. Brak połączenia wewnątrz kafla z trasą na wschód. Na N zero węzłów granicznych, na W brak grafu Bacieczek Północ w bazie.
- DK8 5 dróg, 1 na trasie, 0 FAIL i UWAGA, 3 PRZEJŚCIA. Way 1220009817 ma po obu stronach Z 125,45 m i jezdnię 6,50 m, korekta osi 0,25 m. Ostatni punkt lokalny (1024,481, 388,267) wypada za krawędzią 1024 m. Potwierdzenie w probe.log po dodaniu wydruku współrzędnych przy miss += 1 w prywatnej kopii route_obstacles. Wymaga próby na obu załadowanych kaflach.
- OSM w osm-aktualne-way.json obejmuje sześć dróg. Obie łącznice jednokierunkowe, relacja 3598894 only_straight_on z 99899724. Brak potwierdzenia wszystkich ograniczeń HGV. Minimalny promień linii trasy 24,32 m przy indeksie 402 (od zera, okrąg przez points_en[i−5,i,i+5], minimum po pełnych oknach). Wjazd na działkę, obwiednia naczepy i legalność przejazdu UNVERIFIED.
- Obejrzano cztery mapy PNG i trzy porównania ortofoto z GLB (mapy.png i podglad.png). Na Lodowej zgadza się wlot w kształcie T, różnią się obrysy zabudowy. Wschodni rozplot ma zachowany układ odnóg, na zachodzie boczne wloty są wyraźniej wydzielone w modelu. Kadry kończą się na granicy danych. Bez oceny oznakowania z kabiny.

## Testy i odtworzenie

Cztery wymagane pliki budżetowe 75 passed, 2 skipped. Pełny GIS po uzupełnieniu prywatnej kopii 4968 passed, 57 failed, 169 skipped, 1 xfailed, 2 errors (4670,92 s). Pierwsza kolekcja miała 18 błędów. Lista wyjatki.txt, szczegóły gis.log. Brak katalogu dla tej trasy potwierdzony przez test_region_catalog_0267. Dwa błędy test_fire_station_r7. Wśród niezaliczonych także test_city_budget_s25, tile_graph, testy innych regionów i zasobów. Bez równoważnego przebiegu kontrolnego nie kwalifikuję wszystkich jako bazowe.

Użyto wyłącznie wrappera scripts/cli-jobs/wgpy.cmd z bazy lidera, KAMION_OFFLINE=1, przy powtórzeniu szwów PYTHONUTF8=1 i PYTHONIOENCODING=utf-8. Polecenia w pierwszych liniach logów. Po stagingu i build_region --offline-index kolejno check-route, build_world --context --refresh-restrictions, export-route, qa_report, junction_topview, edge_closures_check, route_obstacles, seams, budgets i pełny GIS. Slot heavy zwolniony. Pełny pytest uruchomiono z .local. Import Unity, PHONE_RUN, Win64 i VQA High clear/overcast przed i po oczekują na lidera. Brak sceny bazowej tego pola.

## Przekazanie

Zmiany obejmują Data/Regions/bialystok-zawady-zachod (graf, teren, opis orto, budynki, trasa, restrictions, punkty QA, overrides i generated), trzy manifesty Data/SourceManifests tego ID, ADR 0375, STATUS.md i dowody. Prywatne dane poza Git w artifacts/bialystok-zawady-zachod/.local/Data/raw/derived/bialystok-zawady-zachod w tym worktree. Nie usuwać przed odbiorem. Zakaz zapisu do wspólnego derived i poza worktree zachowany. Raport i dowody przechowywane pod ID kafla.

Lider przenosi produkty prywatne do buildu, dodaje region_menu, region_catalog, build_regions, route_links i tile_graph, sprawdza KNAV/KRTG i powtarza GIS na pełnej bazie. Po otrzymaniu zachodniego grafu uruchamia pod heavy przez wgpy.cmd polecenie tools/worldgen/qa/seams.py --tiles bialystok-zawady-zachod,bialystok-bacieczki-polnoc. Następnie import i przejazdy w obu dozwolonych kierunkach, w tym weryfikacja ostatniej próbki na DK8 i zapór.
