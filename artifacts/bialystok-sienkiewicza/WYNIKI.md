# Białystok Sienkiewicza — kafel 4, ADR 0364

**Świat offline wygenerowany. Wstrzymać import i aktywację.** Kontrola zapór zwraca 1. Z siedmiu par sześć rozwiązuje ResolveClosures. Sienkiewicza 207923556 i Legionowa 261468665 przy N=593151 przecinają się pod kątem 53° (odstęp 0 m). Patrz closures.log i ADR. Lider powinien obsłużyć krótkie wyloty wspólnego węzła i powtórzyć wgpy.cmd tools/worldgen/qa/edge_closures_check.py bialystok-sienkiewicza.

## Pomiary

Przed budową dostępne były pin i manifesty, bez świata i trasy. Staging SHA objął 15 plików, 617469195 B. Po budowie bbox zgodny z ADR, orto 8192² bez braków, NMT 2049² bez braków, zakres 123,30–153,41 m. Graf 1622 węzły, 1808 krawędzi, 2222 budynki. High 64 GLB (1158343416 B), Low 64 (384465524 B). Prywatne Data/raw/derived/bialystok-sienkiewicza na E: pozostawić do integracji. SHA256.txt podaje sumy i bajty.

Wykonano stage-tile.ps1 -CheckOnly, następnie staging na fizycznym E: i przez wgpy.cmd z KAMION_OFFLINE=1 polecenia

    tools/worldgen/wave_inputs.py artifacts/codex-bialystok-prep-s25/wejscia --tiles bialystok-sienkiewicza --write
    tools/worldgen/build_region.py --region bialystok-sienkiewicza --offline-index

Czas tych etapów UNVERIFIED. Dalsze polecenia i czasy w commands.txt. Build świata 6615 s, eksport 39 s. Pierwsze błędy konsoli szwów i brak pliku punktów QA usunięto przez PYTHONIOENCODING=utf-8 i junction_checks.authored.json. Cztery moduły budżetowe 75 zaliczonych, 2 pominięte. Dodatkowe GIS 272/272. Pełnego tests/gis nie uruchamiano ze względu na zapis do innych regionów. Szacunki z streetscape_qa bez okluzji ponad górny próg docs/06 w 10/18 kadrach High (maks. 3227846 trójkątów) i 13/18 Low (maks. 1662859). Wymagany pomiar PC.

## Przejazd i szwy

63 węzły, 1235 punktów, 2469 m od Bitwy przez ciąg al. Tysiąclecia PP, Jurowieckiej i Sienkiewicza do al. Piłsudskiego. KRTG 1808 krawędzi, 20 ze 102 relacji nieprzypisanych. Na trasie zero zgłoszeń spójności (poza nią 143, w tym 8 przeszkód w pasie). route_obstacles.json wykazuje 0 kolizji i 0 przeszkód wizualnych. Bez potwierdzonej nawierzchni próbka 0 poza szwem o 0,873 m i 673–677 na Jurowieckiej w813157014 koło (778074,594183). Sprawdzić ciągłość collidera w Win64, patrz locate.py i locate.log.

C 24 drogi, jedna na trasie, 12 wpisów przejść. Bojary 28 dróg, 16 wpisów przejść. Obie pary bez FAIL i UWAGA. Na Bitwy zgodne osie i szerokość 6,5 m. Piaski i Antoniuk bez grafów w bazie, UNVERIFIED. Powtórzyć szwy po scaleniu.

Obejrzano qa.png i porównania w junctions. Na Bitwy i obu jezdniach Tysiąclecia widać kontynuację osi do granicy. W kadrze luka widoczny asfalt nie potwierdza kolizji. Kadr wjazdy pokazuje uproszczone place i dojazdy względem orto. Dla 392226308, 392226374, 392226375 wjazd, promienie, znaki i legalność HGV UNVERIFIED. Brak bieżącej weryfikacji terenowej i aktualizacji poza przypiętym PBF. Nie aktywowano zlecenia.

Po naprawie zapór lider sprawdza PHONE_RUN, import Win64 pod heavy, VQA High clear/overcast i przejazdy w obu kierunkach. Brak sceny bazowej, import i VQA oczekują. Dopiero po odbiorze uzupełnić region_menu, region_catalog, build_regions, route_links i tile_graph. KRTG z meta dołączone, KNAV oczekuje.
