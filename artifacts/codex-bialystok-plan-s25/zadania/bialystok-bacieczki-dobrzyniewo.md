# bialystok-bacieczki-dobrzyniewo — nowy kafel Białegostoku

ADR: 0379

Nowy kafel nr 19 na mapie. Fala miejska 3. Odbierz skraj miasta przy Królewskiej i Dobrzyniewskiej oraz styki z Knyszyńską i Bacieczkami Północ.

- Pole `(-3,1)` na siatce 2048 m. EPSG:2180 bbox `[770827, 597247, 772875, 599295]`. Kotwica `[771851, 598271]`, Z z NMT w PL-EVRF2007-NH.
- Powiat podstawowy `2061`, dodatkowe `2002`. Przecięcie z PRG 0.349929 km². Generuj cały prostokąt, zachowując połączenia dróg poza granicą miasta.
- Główne osie z przypiętego PBF: Królewska, way 202116317, Pogodna, Dobrzyniewska, way 903821416, way 76084099, way 202116315. Dodatkowe waye klas drogowych w całym polu: 51 (najdłuższe: Spacerowa, Dworska, Zamkowa, way 751141331).
- Kandydaci OSM **UNVERIFIED** do przejazdu i fikcyjnego zlecenia: way 207645613 (~3132 m² w polu, punkt 772867/597330). Wjazd ciężarówki, promień skrętu i ograniczenia udokumentuj po porównaniu grafu, aktualnych otwartych danych i ortofoto. Marka w grze jest fikcyjna.

## Punkty szwu do kontroli

Współrzędne E/N mierzone na OSM przed budową. Way ID i punkty pomogą wybrać węzły kontrolne oraz porównać obie jezdnie. Założenie o przejeździe pozostaje UNVERIFIED do czasu odbioru.

| Bok / linia [m] | Sąsiad | Przecięcia głównych osi (E, N) |
|---|---|---|
| N / 599295 | poza zakresem obecnego planu | Królewska [260806577] (771117.57, 599295.00), Pogodna [99899791] (771543.14, 599295.00) |
| E / 772875 | bialystok-bacieczki-polnoc | brak głównych osi w inwentaryzacji. Sprawdź drogi niższych klas |
| S / 597247 | bialystok-knyszynska | Dobrzyniewska [1393121148] (771509.03, 597247.00) |
| W / 770827 | dk65-02 | brak głównych osi w inwentaryzacji. Sprawdź drogi niższych klas |

## Wykonanie

1. Ustaw `$rid = 'bialystok-bacieczki-dobrzyniewo'`. Pracuj w osobnym worktree od bazy przekazanej przez lidera. Przeczytaj `CLAUDE.md`, `docs/owner/AGENT-RULES.md`, `docs/06*` i [PRZEPIS.md](../PRZEPIS.md). Lider zapewnia rejestr oraz prywatny staging i przydziela numer ADR. Wspólne manifesty źródeł i pliki konfiguracji są po stronie lidera.
2. Wykonaj ingest z manifestem → build_region. Jeżeli lider dostarczy zaakceptowany indeks, wybierz offline-index z jego planem. Zapisz pin NMT, `route_endpoints.json` i punkty QA. Wybierz przebieg od szwu po legalnym i przejezdnym ciągu z priorytetu powyżej, potem uruchom `--check-route`.
3. Uruchom `build_world --context --refresh-restrictions` i `export-route` z recepty pod slotem heavy. Uruchom zestaw pomiarów GIS i cztery testy budżetowe. Kolejne testy GIS oraz szwy z dostępnymi sąsiadami są bramką przekazania. Obejrzyj zestawienia ortofoto z geometrią. Gdy zabraknie legalnego połączenia dla trasy kontrolnej, użyj procedury kafla kontekstowego z recepty i oddaj konkretny log błędu do lidera.
4. W opcjonalnym imporcie Win64 weź slot heavy, sprawdź PHONE_RUN, wykonaj VQA High clear/overcast przed i po tam, gdzie istnieje scena bazowa, i obejrzyj PNG. Gdy oddajesz wynik offline, oznacz import i VQA Unity jako oczekujące na odbiór lidera. Polecenia wykonuj na pierwszym planie. WIP i wpis STATUS.md z następną komendą po każdym etapie.

## Pliki i kryterium odbioru

- `Data/regions/bialystok-bacieczki-dobrzyniewo/` (użyj pisowni śledzonej przez Git), w tym `region.yaml`, graf, teren, budynki, ortho, manifest, trasa, restrictions, authored overrides i `generated/` tego kafla.
- Zatwierdź dozwolone manifesty per kafel: `Data/SourceManifests/*bialystok-bacieczki-dobrzyniewo*.json`. Opcjonalne KNAV/KRTG i ich .meta wyłącznie dla tego ID w `game/Assets/_Project/UI/Resources/CabDisplay/Nav/`. Zmień wyłącznie własny `STATUS.md` oraz ADR `docs/adr/<numer-od-lidera>-kafel-bialystok-bacieczki-dobrzyniewo.md`.
- Poza Gitem: dostarcz `Data/raw/derived/bialystok-bacieczki-dobrzyniewo/`, a po opcjonalnym imporcie `game/Assets/_Generated/World/bialystok-bacieczki-dobrzyniewo/`. Dowody w `artifacts/bialystok-bacieczki-dobrzyniewo/` obejmują sumy SHA, polecenia, czasy i rozmiary, logi testów i raporty szwów. Wspólne katalogi, build_regions, route_links i tile_graph integruje lider.
- Odbiór offline: zgodne bbox i SHA, raster 8192², pełna heightmapa 2049², 64 chunki na tier, skuteczny eksport trasy, brak kolizji na trasie, cztery testy budżetowe zielone, wyniki GIS i szwów z listą wyjątków bazowych. Wynik kontekstowy wymaga zatwierdzenia przez lidera. Odbiór po imporcie: dowód Win64 i przejazd na dostępnych szwach, zgodnie z receptą.
