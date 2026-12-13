# Dojlidy–Stoczni · 12.12.2026

Wynik offline z trasą, do integracji. Scalenie main 3ade43f96. Zmiany w Data/Regions/bialystok-dojlidy-stoczni (graf, budynki, opisy rastrów, manifest, trasa, kamery, reguła dachów i restrykcje), trzy manifesty Data/SourceManifests, ADR 0371, STATUS.md i dowody w tym katalogu.

## Produkty dla lidera

Ze względu na zakaz zapisu do docelowych derived i generated po wznowieniu budowałem w prywatnej kopii offline pod tym raportem. Przenieść generated z katalogu dowodów do Data/Regions/bialystok-dojlidy-stoczni/generated i offline/Data/raw/derived/bialystok-dojlidy-stoczni do analogicznego katalogu buildu. Drugi produkt lokalny poza Git, 247 plików, 973 653 080 B. derived.sha256 względem offline. Sprawdzono zgodność plików regionu z kopią. Nie kopiować całego offline.

CheckOnly 15 plików, 596 008 238 B, resume-check.log i input-sha256.csv. build_region --offline-index 145,28 s. Pod slotem heavy, KAMION_OFFLINE=1, wgpy.cmd -B tools/worldgen/roads/build_world.py --region bialystok-dojlidy-stoczni z opcją --check-route, następnie --context --refresh-restrictions. Build 849,89 s, po włączeniu roof_weathering 765,55 s. Z offline wykonano pwsh -File ../offline-qa.ps1 oraz wgpy.cmd -B artifacts/bialystok-dojlidy-stoczni/measure.py. Logi eksportu i QA zawierają polecenia i czasy. Eksport Git sąsiada S z south-ref.txt odłożono z kopii Data/Regions do offline/saved przed retestem.

## Pomiary

- measure-before.json i measure-after.json. EPSG:2180 [783115,589055,785163,591103], kotwica [784139,590079,138.97]. Orto 8192² i NMT 2049² bez luk. 174 węzły, 190 krawędzi, 20 120,33 m, 690 budynków. Sprawdzono SHA manifestów, rastrów, GLB i instancji.
- High 0 → 64 chunki, 597 652 000 B. Low 0 → 64, 291 095 564 B. W 12 kadrach city_outer maksima High 1 601 365 / 2 400 000, Low 541 932 / 1 050 000 trójkątów. Zero przekroczeń według test_city_budget_s25.py.
- DK19 W–S, 15 węzłów, 565 punktów, eksport 1128,89 m, po polilinii QA 1128,7 m. 0 kolizji i przeszkód wizualnych. trace.log pokazuje 3 próbki poza zakresem ±1024 m, żadnej luki wewnątrz. Osiem lane_blind_end poza trasą, Stawowa odłączona (1 krawędź), jedna ściana path_asphalt 0,296 m.
- Szew S z Zabłudowską c96584991, 4 drogi, 1 na trasie, 0 FAIL i UWAGA. Oś (783980,97 / 589055), szerokość 11,5 m po obu stronach w modelu sieciowym. Brak dwustronnego pomiaru GLB. Zachód bez grafu Kolonii. Sprawdzić Stoczni Gdańskiej i DK19, pas środkowy i parę zapór 700408617 (edge-closures exit 1 przed ResolveClosures). Na N siedem przecięć OSM poza klasami przejezdnymi, na E sześć przejezdnych z siedmiu.
- Obejrzano review.png, pięć porównań ortofoto–GLB, portale i plac. Osie dochodzą do granic. Prostokątne parkingi w GLB upraszczają podział placu. Trzy dojazdy serwisowe do 197347294, ograniczenia i dane OSM w measure-after.json oraz osm-*. Wjazd, promień zestawu, legalność i dostęp UNVERIFIED. Bez aktywnego zlecenia.

## Regresja

Cztery pliki budżetowe przez wgpy.cmd -B -m pytest -q -ra, 75 zaliczonych, 2 pominięte przez brak bazowych instancji i chunków (pytest-budzety.log). Pełny tests/gis w kopii z sąsiadem przed poprawką dachów, 5005 passed, 26 failed, 167 skipped, 1 xfailed w 4357,76 s. Listę failures.txt sprawdzono ponownie po podmianie katalogów obu regionów na stan rodzica main z merge. 20 niepowodzeń powtarza się w tej kopii bazowej (baseline.log), w tym budżety innych kafli, dane źródłowe i raporty. Wynik może zależeć od dostępności danych w kopii.

Po przebudowie bez dodatkowego grafu sąsiada ponowiono 26 przypadków i cztery zestawy budżetowe. retest.log zawiera 76 passed, 25 failed, 2 skipped. Dachy przeszły. Poza 20 bazowymi pozostają test_catalog_covers_generated_tiles, test_check_passes_on_the_committed_catalog, test_refresh_replaces_stale_derived_fields_and_set, test_catalog_has_all_regions i test_committed_graph_is_fresh. Pełnej puli po poprawce nie powtarzano.

Lider integruje produkty, dopisuje region do region_menu, region_catalog i build_regions, łączy route_links oraz odświeża tile_graph. Powtórzyć GIS i oba szwy, sprawdzić PHONE_RUN, import Win64 pod slotem, przejazd W–S i Stocznią oraz VQA High clear/overcast po imporcie i przed/po w istniejącym sąsiedzie. Brak sceny bazowej nowego pola. Unity nie uruchamiano.
