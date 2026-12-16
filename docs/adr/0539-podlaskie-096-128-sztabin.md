# ADR 0539 • Sztabin, podlaskie-096-128

## Decyzja

Karta 154, siatka ADR 0203 (-4,28). Jak w ADR 0166, zachowujemy źródła i odtwarzalny odcinek kontrolny. Proponowany wlot od północy do akceptacji lidera. Augustowska łączy dwa szwy i pozwala sprawdzić rozdzielenie jezdni. W EPSG:2180 od [770342.185,654591] do [770827,653797.988]. NMT 2025 PL-EVRF2007-NH, kotwica [769803,653567,122.71]. Orto 2024 i BDOT10k 2001 oraz 2011. Indeks offline prep3, OSM podlaskie-261108 © OpenStreetMap contributors ODbL.

Stosujemy regionalną paletę small_town z ADR 0336. Przy starym trakcie widać krótkie przedogródki i dachy o różnych orientacjach. Bez wymuszania funkcji i konkretnych wzorców w6/w16/w17. Zachowujemy surowy rekord B8F2 w buildings.geojson. W overrides.yaml korygujemy wyłącznie wysokość bryły tego obiektu. Podstawa LoD1 4,36 m jest poza zakresem NMT 114,02–138,86 m. Rzędna dachu 126,78 m minus mediana terenu 123,045 m daje 3,73 m WORKING_VALUE. Potwierdzić w NMPT.

## Konsekwencje

Przejazd kontrolny 977 m, 489 punktów. Brak przeszkód w obwiedni QA. Przy węźle 1997396189 sprawdzić krawężnik bocznego wlotu Akacjowej. Przed akceptacją wymagane testy par szwów i playera, kontrola zapór W/E i potwierdzenie ograniczeń ciężarowych. Raport i dowody w artifacts/tile-podlaskie-096-128-s25/WYNIKI.md.
