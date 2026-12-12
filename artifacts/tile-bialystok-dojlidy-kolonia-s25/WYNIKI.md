# Dojlidy-Kolonia — wynik offline, ADR 0362

Gałąź tile-bialystok-dojlidy-kolonia-s25 po scaleniu main 9eadcb402. Przed pracą były tylko pin NMT, overrides i przybliżone końce. Po pracy są region, graf, budynki, teren, ortho, manifest, restrictions, punkty QA, trasa i generated w Data/Regions/bialystok-dojlidy-kolonia, manifest far-field w Data/SourceManifests oraz KRTG z meta w CabDisplay/Nav. Zachowano regułę fasad i pin 2025. Dane derived pozostają w fizycznym worktree na E: (1 107 103 903 B).

## Pomiary

- Staging 15 plików, 599 417 755 B. Pole EPSG:2180 [781067,589055,783115,591103], kotwica [782091,590079,150.26] PL-EVRF2007-NH. NMT 2049², 133,92–159,69 m, brak luk. Orto 8192², 0 brakujących pikseli. SHA manifestu 6/6 zgodne, TIFF zgodny z ortho.json. Szczegóły w verify.txt i sha256.txt.
- 405 węzłów, 452 krawędzie, 1499 budynków, 41 hal i 33 doki. 64 chunki High 689 593 888 B, 64 Low 321 654 792 B. Build regionu 96,43 s, build świata 2324,83 s i po zmianie 2698,84 s. Polecenia i czasy w run.txt. Staging z fizycznego katalogu przez pwsh -NoProfile -File artifacts/codex-bialystok-prep-s25/stage-tile.ps1 -Region bialystok-dojlidy-kolonia -Root (Get-Location).Path, najpierw z -CheckOnly. Obie generacje pod heavy, slot zwolniony.
- Wariant before przez Zalesie 2359,4 m, 26 węzłów, 1181 punktów. Po via przez Suchowolca 2775,7 m, 30 węzłów, 1388 punktów. Kuronia → Suchowolca → Zabłudowska, 13 way trunk bez jawnego zakazu HGV w wybranych tagach PBF 2026-11-08 (access.json). Legalność i przejazd zestawu w terenie UNVERIFIED. qa_report.py liczy najkrótszą trasę bez via, jego PNG i QA JSON pokazują skrót. Wiążące są route_start.json, export.log i route_obstacles.json.
- Obie próby 0 kolizji, 0 przeszkód wizualnych, 1 próbka bez nawierzchni. Po zmianie E lokalne −1024,054 m, czyli 5,4 cm poza zachodnim szwem (surface.log). Sprawdzić z sąsiadem. Na 9 drogach z Dojlidami 0 FAIL, 4 wiersze przejść, w tym Kuronia 8 i 8,5 m do 8,25 m na szwie (seam.md). Osiem punktów karty zgodnych do 0,01 m w seams.json. Brak grafów Skorup, Dojlid-Stoczni i Dojlid Górnych w tej bazie.
- Cztery moduły budżetowe 75 zaliczonych, 2 pominięte. Pięć kolejnych modułów GIS 251 zaliczonych, 3 pominięte z powodu braku świata bazowego. Pełny tests/gis wymaga prywatnej kopii innych regionów i może je regenerować, poza zakresem. Szacunki docs/06 bez occlusion culling dla 13 kamer dają High maks. 1 981 242 (0 powyżej 2 mln), Low 734 864 (3 powyżej 600 tys., route_s0173, s1213 i s1560). To hipotezy, FPS UNVERIFIED.

## Kontrola i wyjątki

Obejrzano cztery PNG GIS i sześć par orto–GLB w junctions. Widoczny łuk Kuronia i skrzyżowanie z Suchowolca. Przy Kalicińskiego model ma krótki północny wlot, na orto widać ścieżkę. Przy hali na południe od Kuronia model pokazuje krótki dojazd, którego ciągłości nie potwierdza orto z 2024-05-27. Warstwa topview pokazuje nawierzchnie, nie dowodzi drożności bram.

| Teren OSM | Obserwacja z yards.json i orto |
|---|---|
| 318838827 | Hala i plac na północ od Kuronia. Brama 4751530085, dojazd 210868225 private. |
| 234838470 | Wschodni wjazd od Kalicińskiego, brama 9098661859 i szlaban 9098661869. Droga 984030317 private. |
| 884075752 | Hale po wschodniej stronie łuku, brama 10875245418 przy 1169551408 private. |

W każdym przypadku dostęp zestawu, światło bramy i promień skrętu UNVERIFIED. Nie aktywowano zlecenia. Analiza dotyczy przypiętych danych, bez bieżącej wizji lokalnej.

- edge_closures_check exit 1 dla Plażowej 253839997 i 484612099, przecięcie 93° przed ResolveClosures. Skontrolować w playerze.
- 18 przypadków road_consistency, w tym 17 lane_blind_end i jedna przeszkoda poza trasą. W korytarzu po zmianie 0 → 2 zakończenia pasów przy wschodnim szwie (280926059 i 210488456). Pięć ścian terenu powyżej 0,15 m, najwyższa 0,412 m. 5 z 13 P-23 poza powierzchnią według generatora. Bez potwierdzenia w Unity.

## Przekazanie

Lider dołącza ID do region_menu, region_catalog, build_regions, route_links i tile_graph, sprawdza pozostałe szwy i wykonuje import Win64 pod heavy po kontroli PHONE_RUN. Brak sceny bazowej nowego pola. Wymagane High clear i overcast, porównanie z orto, przed/po w Dojlidach i przejazd w dozwolonych kierunkach z kontrolą nawierzchni, zapór, pasów i streamingu. Unity i VQA oczekują. Dowody lokalne w artifacts/bialystok-dojlidy-kolonia tego worktree. Bez publikacji poza worktree.
