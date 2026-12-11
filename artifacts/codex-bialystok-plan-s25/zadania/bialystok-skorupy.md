# bialystok-skorupy — nowy kafel Białegostoku

ADR: 0361

Nowy kafel nr 1 na mapie. Fala miejska 1. Domknij przejazd Ciołkowskiego–Sulika i Baranowicką. Sprawdź dojazd do fikcyjnego placu przy Przemysłowej.

- Pole `(2,-2)` na siatce 2048 m. EPSG:2180 bbox `[781067, 591103, 783115, 593151]`. Kotwica `[782091, 592127]`, Z z NMT w PL-EVRF2007-NH.
- Powiat podstawowy `2061`, dodatkowe `2002`. Przecięcie z PRG 3.196537 km². Generuj cały prostokąt, zachowując połączenia dróg poza granicą miasta.
- Główne osie z przypiętego PBF: Konstantego Ciołkowskiego, Baranowicka, Plażowa, Generała Nikodema Sulika, Szosa Baranowicka, Księdza Stanisława Suchowolca, Dojlidy Fabryczne. Dodatkowe waye klas drogowych w całym polu: 483 (najdłuższe: Zaścianki, Dojnowska, way 235062022, Leśna, Wczasowa).
- Kandydaci OSM **UNVERIFIED** do przejazdu i fikcyjnego zlecenia: way 236012465 (~201677 m² w polu, punkt 781910/592689), way 235062026 (~142970 m² w polu, punkt 781847/591730), way 760002114 (~53335 m² w polu, punkt 782389/591834). Wjazd ciężarówki, promień skrętu i ograniczenia udokumentuj po porównaniu grafu, aktualnych otwartych danych i ortofoto. Marka w grze jest fikcyjna.

## Punkty szwu do kontroli

Współrzędne E/N mierzone na OSM przed budową. Way ID i punkty pomogą wybrać węzły kontrolne oraz porównać obie jezdnie. Założenie o przejeździe pozostaje UNVERIFIED do czasu odbioru.

| Bok / linia [m] | Sąsiad | Przecięcia głównych osi (E, N) |
|---|---|---|
| N / 593151 | bialystok-pieczurki | Konstantego Ciołkowskiego [1120729062] (782332.78, 593151.00), Konstantego Ciołkowskiego [263729776] (782382.82, 593151.00), Generała Nikodema Sulika [191950495] (782418.87, 593151.00), Generała Nikodema Sulika [263787044] (782459.75, 593151.00) |
| E / 783115 | poza zakresem obecnego planu | Szosa Baranowicka [175716261] (783115.00, 592895.94), Szosa Baranowicka [228098035] (783115.00, 592903.45) |
| S / 591103 | bialystok-dojlidy-kolonia | Księdza Stanisława Suchowolca [210488455] (781458.92, 591103.00), Plażowa [253839997] (781916.81, 591103.00) |
| W / 781067 | bialystok-mickiewicza | Myśliwska [25447110] (781067.00, 591286.24), Dojlidy Fabryczne [229136624] (781067.00, 591624.65), Konstantego Ciołkowskiego [279872872] (781067.00, 592328.84), Konstantego Ciołkowskiego [665619497] (781067.00, 592342.64) |

## Wykonanie

1. Ustaw `$rid = 'bialystok-skorupy'`. Pracuj w osobnym worktree od bazy przekazanej przez lidera. Przeczytaj `CLAUDE.md`, `docs/owner/AGENT-RULES.md`, `docs/06*` i [PRZEPIS.md](../PRZEPIS.md). Lider zapewnia rejestr oraz prywatny staging i przydziela numer ADR. Wspólne manifesty źródeł i pliki konfiguracji są po stronie lidera.
2. Wykonaj ingest z manifestem → build_region. Jeżeli lider dostarczy zaakceptowany indeks, wybierz offline-index z jego planem. Zapisz pin NMT, `route_endpoints.json` i punkty QA. Wybierz przebieg od szwu po legalnym i przejezdnym ciągu z priorytetu powyżej, potem uruchom `--check-route`.
3. Uruchom `build_world --context --refresh-restrictions` i `export-route` z recepty pod slotem heavy. Uruchom zestaw pomiarów GIS i cztery testy budżetowe. Kolejne testy GIS oraz szwy z dostępnymi sąsiadami są bramką przekazania. Obejrzyj zestawienia ortofoto z geometrią. Gdy zabraknie legalnego połączenia dla trasy kontrolnej, użyj procedury kafla kontekstowego z recepty i oddaj konkretny log błędu do lidera.
4. W opcjonalnym imporcie Win64 weź slot heavy, sprawdź PHONE_RUN, wykonaj VQA High clear/overcast przed i po tam, gdzie istnieje scena bazowa, i obejrzyj PNG. Gdy oddajesz wynik offline, oznacz import i VQA Unity jako oczekujące na odbiór lidera. Polecenia wykonuj na pierwszym planie. WIP i wpis STATUS.md z następną komendą po każdym etapie.

## Pliki i kryterium odbioru

- `Data/regions/bialystok-skorupy/` (użyj pisowni śledzonej przez Git), w tym `region.yaml`, graf, teren, budynki, ortho, manifest, trasa, restrictions, authored overrides i `generated/` tego kafla.
- Zatwierdź dozwolone manifesty per kafel: `Data/SourceManifests/*bialystok-skorupy*.json`. Opcjonalne KNAV/KRTG i ich .meta wyłącznie dla tego ID w `game/Assets/_Project/UI/Resources/CabDisplay/Nav/`. Zmień wyłącznie własny `STATUS.md` oraz ADR `docs/adr/<numer-od-lidera>-kafel-bialystok-skorupy.md`.
- Poza Gitem: dostarcz `Data/raw/derived/bialystok-skorupy/`, a po opcjonalnym imporcie `game/Assets/_Generated/World/bialystok-skorupy/`. Dowody w `artifacts/bialystok-skorupy/` obejmują sumy SHA, polecenia, czasy i rozmiary, logi testów i raporty szwów. Wspólne katalogi, build_regions, route_links i tile_graph integruje lider.
- Odbiór offline: zgodne bbox i SHA, raster 8192², pełna heightmapa 2049², 64 chunki na tier, skuteczny eksport trasy, brak kolizji na trasie, cztery testy budżetowe zielone, wyniki GIS i szwów z listą wyjątków bazowych. Wynik kontekstowy wymaga zatwierdzenia przez lidera. Odbiór po imporcie: dowód Win64 i przejazd na dostępnych szwach, zgodnie z receptą.
