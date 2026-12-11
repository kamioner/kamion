# bialystok-pieczurki-grabowka — nowy kafel Białegostoku

ADR: 0373

Nowy kafel nr 13 na mapie. Fala miejska 2. Obsłuż krótki wąs PRG i połączenia Ciołkowskiego oraz Przemysłowej poza jego obrysem.

- Pole `(3,-1)` na siatce 2048 m. EPSG:2180 bbox `[783115, 593151, 785163, 595199]`. Kotwica `[784139, 594175]`, Z z NMT w PL-EVRF2007-NH.
- Powiat podstawowy `2061`, dodatkowe `2002`. Przecięcie z PRG 0.018376 km². Generuj cały prostokąt, zachowując połączenia dróg poza granicą miasta.
- Główne osie z przypiętego PBF: Białostocka, way 436230904, Konstantego Ciołkowskiego, way 939390995, Przemysłowa, way 820382927, way 1137812798. Dodatkowe waye klas drogowych w całym polu: 228 (najdłuższe: Jodłowa, way 764576078, Wiśniowa, Świętego Marka, way 41529017).
- Kandydaci OSM **UNVERIFIED** do przejazdu i fikcyjnego zlecenia: way 764576064 (~72330 m² w polu, punkt 783616/594934), way 686846915 (~58952 m² w polu, punkt 784071/595037), way 686846911 (~2245 m² w polu, punkt 784173/594771). Wjazd ciężarówki, promień skrętu i ograniczenia udokumentuj po porównaniu grafu, aktualnych otwartych danych i ortofoto. Marka w grze jest fikcyjna.

## Punkty szwu do kontroli

Współrzędne E/N mierzone na OSM przed budową. Way ID i punkty pomogą wybrać węzły kontrolne oraz porównać obie jezdnie. Założenie o przejeździe pozostaje UNVERIFIED do czasu odbioru.

| Bok / linia [m] | Sąsiad | Przecięcia głównych osi (E, N) |
|---|---|---|
| N / 595199 | bialystok-bagnowka-sowlany | Przemysłowa [81710303] (783711.11, 595199.00) |
| E / 785163 | poza zakresem obecnego planu | brak głównych osi w inwentaryzacji. Sprawdź drogi niższych klas |
| S / 593151 | poza zakresem obecnego planu | Białostocka [430998458] (784741.35, 593151.00) |
| W / 783115 | bialystok-pieczurki | Konstantego Ciołkowskiego [614216220] (783115.00, 593655.29), tertiary [1453402568] (783115.00, 594542.33) |

## Wykonanie

1. Ustaw `$rid = 'bialystok-pieczurki-grabowka'`. Pracuj w osobnym worktree od bazy przekazanej przez lidera. Przeczytaj `CLAUDE.md`, `docs/owner/AGENT-RULES.md`, `docs/06*` i [PRZEPIS.md](../PRZEPIS.md). Lider zapewnia rejestr oraz prywatny staging i przydziela numer ADR. Wspólne manifesty źródeł i pliki konfiguracji są po stronie lidera.
2. Wykonaj ingest z manifestem → build_region. Jeżeli lider dostarczy zaakceptowany indeks, wybierz offline-index z jego planem. Zapisz pin NMT, `route_endpoints.json` i punkty QA. Wybierz przebieg od szwu po legalnym i przejezdnym ciągu z priorytetu powyżej, potem uruchom `--check-route`.
3. Uruchom `build_world --context --refresh-restrictions` i `export-route` z recepty pod slotem heavy. Uruchom zestaw pomiarów GIS i cztery testy budżetowe. Kolejne testy GIS oraz szwy z dostępnymi sąsiadami są bramką przekazania. Obejrzyj zestawienia ortofoto z geometrią. Gdy zabraknie legalnego połączenia dla trasy kontrolnej, użyj procedury kafla kontekstowego z recepty i oddaj konkretny log błędu do lidera.
4. W opcjonalnym imporcie Win64 weź slot heavy, sprawdź PHONE_RUN, wykonaj VQA High clear/overcast przed i po tam, gdzie istnieje scena bazowa, i obejrzyj PNG. Gdy oddajesz wynik offline, oznacz import i VQA Unity jako oczekujące na odbiór lidera. Polecenia wykonuj na pierwszym planie. WIP i wpis STATUS.md z następną komendą po każdym etapie.

## Pliki i kryterium odbioru

- `Data/regions/bialystok-pieczurki-grabowka/` (użyj pisowni śledzonej przez Git), w tym `region.yaml`, graf, teren, budynki, ortho, manifest, trasa, restrictions, authored overrides i `generated/` tego kafla.
- Zatwierdź dozwolone manifesty per kafel: `Data/SourceManifests/*bialystok-pieczurki-grabowka*.json`. Opcjonalne KNAV/KRTG i ich .meta wyłącznie dla tego ID w `game/Assets/_Project/UI/Resources/CabDisplay/Nav/`. Zmień wyłącznie własny `STATUS.md` oraz ADR `docs/adr/<numer-od-lidera>-kafel-bialystok-pieczurki-grabowka.md`.
- Poza Gitem: dostarcz `Data/raw/derived/bialystok-pieczurki-grabowka/`, a po opcjonalnym imporcie `game/Assets/_Generated/World/bialystok-pieczurki-grabowka/`. Dowody w `artifacts/bialystok-pieczurki-grabowka/` obejmują sumy SHA, polecenia, czasy i rozmiary, logi testów i raporty szwów. Wspólne katalogi, build_regions, route_links i tile_graph integruje lider.
- Odbiór offline: zgodne bbox i SHA, raster 8192², pełna heightmapa 2049², 64 chunki na tier, skuteczny eksport trasy, brak kolizji na trasie, cztery testy budżetowe zielone, wyniki GIS i szwów z listą wyjątków bazowych. Wynik kontekstowy wymaga zatwierdzenia przez lidera. Odbiór po imporcie: dowód Win64 i przejazd na dostępnych szwach, zgodnie z receptą.
