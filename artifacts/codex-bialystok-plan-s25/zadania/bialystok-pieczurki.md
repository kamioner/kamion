# bialystok-pieczurki — nowy kafel Białegostoku

ADR: 0367

Nowy kafel nr 7 na mapie. Fala miejska 1. Odbierz Ciołkowskiego/Sulika i dojazd ul. 42 Pułku Piechoty, z placem jako kandydatem do zadania.

- Pole `(2,-1)` na siatce 2048 m. EPSG:2180 bbox `[781067, 593151, 783115, 595199]`. Kotwica `[782091, 594175]`, Z z NMT w PL-EVRF2007-NH.
- Powiat podstawowy `2061`, dodatkowe `2002`. Przecięcie z PRG 4.063024 km². Generuj cały prostokąt, zachowując połączenia dróg poza granicą miasta.
- Główne osie z przypiętego PBF: Generała Nikodema Sulika, 42 Pułku Piechoty, Konstantego Ciołkowskiego, Jana Brzechwy, Rondo Profesora Andrzeja Łapko, way 606396451, Rondo Ofiar Zbrodni Wołyńskiej. Dodatkowe waye klas drogowych w całym polu: 386 (najdłuższe: way 177045583, Rolna, Pieczurki, Wojciecha Bogusławskiego, Krzysztofa Pendereckiego).
- Kandydaci OSM **UNVERIFIED** do przejazdu i fikcyjnego zlecenia: way 236098696 (~165386 m² w polu, punkt 781381/594511), way 236098700 (~46816 m² w polu, punkt 781720/594470), way 759184241 (~7076 m² w polu, punkt 781433/594177). Wjazd ciężarówki, promień skrętu i ograniczenia udokumentuj po porównaniu grafu, aktualnych otwartych danych i ortofoto. Marka w grze jest fikcyjna.

## Punkty szwu do kontroli

Współrzędne E/N mierzone na OSM przed budową. Way ID i punkty pomogą wybrać węzły kontrolne oraz porównać obie jezdnie. Założenie o przejeździe pozostaje UNVERIFIED do czasu odbioru.

| Bok / linia [m] | Sąsiad | Przecięcia głównych osi (E, N) |
|---|---|---|
| N / 595199 | bialystok-bagnowka | Rondo Generała Brygady Stefana Wiktora Pasławskiego [532791883] (781554.50, 595199.00), Rondo Generała Brygady Stefana Wiktora Pasławskiego [623065485] (781562.25, 595199.00), Jana Brzechwy [542953705] (781569.96, 595199.00) |
| E / 783115 | bialystok-pieczurki-grabowka | Konstantego Ciołkowskiego [614216220] (783115.00, 593655.29), tertiary [1453402568] (783115.00, 594542.33) |
| S / 593151 | bialystok-skorupy | Konstantego Ciołkowskiego [1120729062] (782332.78, 593151.00), Konstantego Ciołkowskiego [263729776] (782382.82, 593151.00), Generała Nikodema Sulika [191950495] (782418.87, 593151.00), Generała Nikodema Sulika [263787044] (782459.75, 593151.00) |
| W / 781067 | bialystok-bojary | trunk_link [606396451] (781067.00, 594272.67), Generała Nikodema Sulika [175054472] (781067.00, 594280.94), Generała Nikodema Sulika [223704943] (781067.00, 594294.65), trunk_link [606396450] (781067.00, 594302.35), 42 Pułku Piechoty [183259035] (781067.00, 594737.18) |

## Wykonanie

1. Ustaw `$rid = 'bialystok-pieczurki'`. Pracuj w osobnym worktree od bazy przekazanej przez lidera. Przeczytaj `CLAUDE.md`, `docs/owner/AGENT-RULES.md`, `docs/06*` i [PRZEPIS.md](../PRZEPIS.md). Lider zapewnia rejestr oraz prywatny staging i przydziela numer ADR. Wspólne manifesty źródeł i pliki konfiguracji są po stronie lidera.
2. Wykonaj ingest z manifestem → build_region. Jeżeli lider dostarczy zaakceptowany indeks, wybierz offline-index z jego planem. Zapisz pin NMT, `route_endpoints.json` i punkty QA. Wybierz przebieg od szwu po legalnym i przejezdnym ciągu z priorytetu powyżej, potem uruchom `--check-route`.
3. Uruchom `build_world --context --refresh-restrictions` i `export-route` z recepty pod slotem heavy. Uruchom zestaw pomiarów GIS i cztery testy budżetowe. Kolejne testy GIS oraz szwy z dostępnymi sąsiadami są bramką przekazania. Obejrzyj zestawienia ortofoto z geometrią. Gdy zabraknie legalnego połączenia dla trasy kontrolnej, użyj procedury kafla kontekstowego z recepty i oddaj konkretny log błędu do lidera.
4. W opcjonalnym imporcie Win64 weź slot heavy, sprawdź PHONE_RUN, wykonaj VQA High clear/overcast przed i po tam, gdzie istnieje scena bazowa, i obejrzyj PNG. Gdy oddajesz wynik offline, oznacz import i VQA Unity jako oczekujące na odbiór lidera. Polecenia wykonuj na pierwszym planie. WIP i wpis STATUS.md z następną komendą po każdym etapie.

## Pliki i kryterium odbioru

- `Data/regions/bialystok-pieczurki/` (użyj pisowni śledzonej przez Git), w tym `region.yaml`, graf, teren, budynki, ortho, manifest, trasa, restrictions, authored overrides i `generated/` tego kafla.
- Zatwierdź dozwolone manifesty per kafel: `Data/SourceManifests/*bialystok-pieczurki*.json`. Opcjonalne KNAV/KRTG i ich .meta wyłącznie dla tego ID w `game/Assets/_Project/UI/Resources/CabDisplay/Nav/`. Zmień wyłącznie własny `STATUS.md` oraz ADR `docs/adr/<numer-od-lidera>-kafel-bialystok-pieczurki.md`.
- Poza Gitem: dostarcz `Data/raw/derived/bialystok-pieczurki/`, a po opcjonalnym imporcie `game/Assets/_Generated/World/bialystok-pieczurki/`. Dowody w `artifacts/bialystok-pieczurki/` obejmują sumy SHA, polecenia, czasy i rozmiary, logi testów i raporty szwów. Wspólne katalogi, build_regions, route_links i tile_graph integruje lider.
- Odbiór offline: zgodne bbox i SHA, raster 8192², pełna heightmapa 2049², 64 chunki na tier, skuteczny eksport trasy, brak kolizji na trasie, cztery testy budżetowe zielone, wyniki GIS i szwów z listą wyjątków bazowych. Wynik kontekstowy wymaga zatwierdzenia przez lidera. Odbiór po imporcie: dowód Win64 i przejazd na dostępnych szwach, zgodnie z receptą.
