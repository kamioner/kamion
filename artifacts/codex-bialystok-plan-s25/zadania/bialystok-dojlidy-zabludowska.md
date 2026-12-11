# bialystok-dojlidy-zabludowska — nowy kafel Białegostoku

ADR: 0372

Nowy kafel nr 12 na mapie. Fala miejska 2. Odbierz ciąg Szosa Zabłudowska–Zabłudowska i dojazdy serwisowe. Sprawdź oba kierunki.

- Pole `(3,-4)` na siatce 2048 m. EPSG:2180 bbox `[783115, 587007, 785163, 589055]`. Kotwica `[784139, 588031]`, Z z NMT w PL-EVRF2007-NH.
- Powiat podstawowy `2061`, dodatkowe `2002`. Przecięcie z PRG 1.048830 km². Generuj cały prostokąt, zachowując połączenia dróg poza granicą miasta.
- Główne osie z przypiętego PBF: Szosa Zabłudowska, Zabłudowska. Dodatkowe waye klas drogowych w całym polu: 129 (najdłuższe: Topolowa, Lipowa, way 1305898174, Liniowa, Łąkowa).
- Kandydaci OSM **UNVERIFIED** do przejazdu i fikcyjnego zlecenia: way 264843214 (~25827 m² w polu, punkt 785060/587893), way 1432555870 (~6690 m² w polu, punkt 784883/588153). Wjazd ciężarówki, promień skrętu i ograniczenia udokumentuj po porównaniu grafu, aktualnych otwartych danych i ortofoto. Marka w grze jest fikcyjna.

## Punkty szwu do kontroli

Współrzędne E/N mierzone na OSM przed budową. Way ID i punkty pomogą wybrać węzły kontrolne oraz porównać obie jezdnie. Założenie o przejeździe pozostaje UNVERIFIED do czasu odbioru.

| Bok / linia [m] | Sąsiad | Przecięcia głównych osi (E, N) |
|---|---|---|
| N / 589055 | bialystok-dojlidy-stoczni | Zabłudowska [1279979837] (783980.97, 589055.00) |
| E / 785163 | poza zakresem obecnego planu | Szosa Zabłudowska [70546013] (785163.00, 587932.96) |
| S / 587007 | poza zakresem obecnego planu | brak głównych osi w inwentaryzacji. Sprawdź drogi niższych klas |
| W / 783115 | bialystok-dojlidy-gorne | brak głównych osi w inwentaryzacji. Sprawdź drogi niższych klas |

## Wykonanie

1. Ustaw `$rid = 'bialystok-dojlidy-zabludowska'`. Pracuj w osobnym worktree od bazy przekazanej przez lidera. Przeczytaj `CLAUDE.md`, `docs/owner/AGENT-RULES.md`, `docs/06*` i [PRZEPIS.md](../PRZEPIS.md). Lider zapewnia rejestr oraz prywatny staging i przydziela numer ADR. Wspólne manifesty źródeł i pliki konfiguracji są po stronie lidera.
2. Wykonaj ingest z manifestem → build_region. Jeżeli lider dostarczy zaakceptowany indeks, wybierz offline-index z jego planem. Zapisz pin NMT, `route_endpoints.json` i punkty QA. Wybierz przebieg od szwu po legalnym i przejezdnym ciągu z priorytetu powyżej, potem uruchom `--check-route`.
3. Uruchom `build_world --context --refresh-restrictions` i `export-route` z recepty pod slotem heavy. Uruchom zestaw pomiarów GIS i cztery testy budżetowe. Kolejne testy GIS oraz szwy z dostępnymi sąsiadami są bramką przekazania. Obejrzyj zestawienia ortofoto z geometrią. Gdy zabraknie legalnego połączenia dla trasy kontrolnej, użyj procedury kafla kontekstowego z recepty i oddaj konkretny log błędu do lidera.
4. W opcjonalnym imporcie Win64 weź slot heavy, sprawdź PHONE_RUN, wykonaj VQA High clear/overcast przed i po tam, gdzie istnieje scena bazowa, i obejrzyj PNG. Gdy oddajesz wynik offline, oznacz import i VQA Unity jako oczekujące na odbiór lidera. Polecenia wykonuj na pierwszym planie. WIP i wpis STATUS.md z następną komendą po każdym etapie.

## Pliki i kryterium odbioru

- `Data/regions/bialystok-dojlidy-zabludowska/` (użyj pisowni śledzonej przez Git), w tym `region.yaml`, graf, teren, budynki, ortho, manifest, trasa, restrictions, authored overrides i `generated/` tego kafla.
- Zatwierdź dozwolone manifesty per kafel: `Data/SourceManifests/*bialystok-dojlidy-zabludowska*.json`. Opcjonalne KNAV/KRTG i ich .meta wyłącznie dla tego ID w `game/Assets/_Project/UI/Resources/CabDisplay/Nav/`. Zmień wyłącznie własny `STATUS.md` oraz ADR `docs/adr/<numer-od-lidera>-kafel-bialystok-dojlidy-zabludowska.md`.
- Poza Gitem: dostarcz `Data/raw/derived/bialystok-dojlidy-zabludowska/`, a po opcjonalnym imporcie `game/Assets/_Generated/World/bialystok-dojlidy-zabludowska/`. Dowody w `artifacts/bialystok-dojlidy-zabludowska/` obejmują sumy SHA, polecenia, czasy i rozmiary, logi testów i raporty szwów. Wspólne katalogi, build_regions, route_links i tile_graph integruje lider.
- Odbiór offline: zgodne bbox i SHA, raster 8192², pełna heightmapa 2049², 64 chunki na tier, skuteczny eksport trasy, brak kolizji na trasie, cztery testy budżetowe zielone, wyniki GIS i szwów z listą wyjątków bazowych. Wynik kontekstowy wymaga zatwierdzenia przez lidera. Odbiór po imporcie: dowód Win64 i przejazd na dostępnych szwach, zgodnie z receptą.
