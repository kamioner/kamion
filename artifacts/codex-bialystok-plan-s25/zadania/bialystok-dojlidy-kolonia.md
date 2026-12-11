# bialystok-dojlidy-kolonia — nowy kafel Białegostoku

ADR: 0362

Nowy kafel nr 2 na mapie. Fala miejska 1. Przedłuż Kuronia od bazy Dojlidy i połącz z Zabłudowską. Sprawdź bramy i place przemysłowe.

- Pole `(2,-3)` na siatce 2048 m. EPSG:2180 bbox `[781067, 589055, 783115, 591103]`. Kotwica `[782091, 590079]`, Z z NMT w PL-EVRF2007-NH.
- Powiat podstawowy `2061`, dodatkowe `2002`. Przecięcie z PRG 4.178979 km². Generuj cały prostokąt, zachowując połączenia dróg poza granicą miasta.
- Główne osie z przypiętego PBF: Jacka Kuronia, Księdza Stanisława Suchowolca, Stoczni Gdańskiej, Dojlidy Górne, Zabłudowska, Grabowa, Świętego Proroka Eliasza. Dodatkowe waye klas drogowych w całym polu: 277 (najdłuższe: Zalesie, Świętego Jana Chrzciciela, Bajeczna, Solnicka, Bukszpanowa).
- Kandydaci OSM **UNVERIFIED** do przejazdu i fikcyjnego zlecenia: way 318838827 (~135771 m² w polu, punkt 781244/590699), way 234838470 (~56939 m² w polu, punkt 781207/590274), way 884075752 (~53379 m² w polu, punkt 781634/590364). Wjazd ciężarówki, promień skrętu i ograniczenia udokumentuj po porównaniu grafu, aktualnych otwartych danych i ortofoto. Marka w grze jest fikcyjna.

## Punkty szwu do kontroli

Współrzędne E/N mierzone na OSM przed budową. Way ID i punkty pomogą wybrać węzły kontrolne oraz porównać obie jezdnie. Założenie o przejeździe pozostaje UNVERIFIED do czasu odbioru.

| Bok / linia [m] | Sąsiad | Przecięcia głównych osi (E, N) |
|---|---|---|
| N / 591103 | bialystok-skorupy | Księdza Stanisława Suchowolca [210488455] (781458.92, 591103.00), Plażowa [253839997] (781916.81, 591103.00) |
| E / 783115 | bialystok-dojlidy-stoczni | Stoczni Gdańskiej [347897304] (783115.00, 589527.51), Zabłudowska [210488456] (783115.00, 589778.49) |
| S / 589055 | bialystok-dojlidy-gorne | Dojlidy Górne [349660706] (781854.48, 589055.00) |
| W / 781067 | bialystok-dojlidy | Grabowa [171563407] (781067.00, 589100.77), Jacka Kuronia [236885860] (781067.00, 590359.68), Jacka Kuronia [275244659] (781067.00, 590371.99) |

## Wykonanie

1. Ustaw `$rid = 'bialystok-dojlidy-kolonia'`. Pracuj w osobnym worktree od bazy przekazanej przez lidera. Przeczytaj `CLAUDE.md`, `docs/owner/AGENT-RULES.md`, `docs/06*` i [PRZEPIS.md](../PRZEPIS.md). Lider zapewnia rejestr oraz prywatny staging i przydziela numer ADR. Wspólne manifesty źródeł i pliki konfiguracji są po stronie lidera.
2. Wykonaj ingest z manifestem → build_region. Jeżeli lider dostarczy zaakceptowany indeks, wybierz offline-index z jego planem. Zapisz pin NMT, `route_endpoints.json` i punkty QA. Wybierz przebieg od szwu po legalnym i przejezdnym ciągu z priorytetu powyżej, potem uruchom `--check-route`.
3. Uruchom `build_world --context --refresh-restrictions` i `export-route` z recepty pod slotem heavy. Uruchom zestaw pomiarów GIS i cztery testy budżetowe. Kolejne testy GIS oraz szwy z dostępnymi sąsiadami są bramką przekazania. Obejrzyj zestawienia ortofoto z geometrią. Gdy zabraknie legalnego połączenia dla trasy kontrolnej, użyj procedury kafla kontekstowego z recepty i oddaj konkretny log błędu do lidera.
4. W opcjonalnym imporcie Win64 weź slot heavy, sprawdź PHONE_RUN, wykonaj VQA High clear/overcast przed i po tam, gdzie istnieje scena bazowa, i obejrzyj PNG. Gdy oddajesz wynik offline, oznacz import i VQA Unity jako oczekujące na odbiór lidera. Polecenia wykonuj na pierwszym planie. WIP i wpis STATUS.md z następną komendą po każdym etapie.

## Pliki i kryterium odbioru

- `Data/regions/bialystok-dojlidy-kolonia/` (użyj pisowni śledzonej przez Git), w tym `region.yaml`, graf, teren, budynki, ortho, manifest, trasa, restrictions, authored overrides i `generated/` tego kafla.
- Zatwierdź dozwolone manifesty per kafel: `Data/SourceManifests/*bialystok-dojlidy-kolonia*.json`. Opcjonalne KNAV/KRTG i ich .meta wyłącznie dla tego ID w `game/Assets/_Project/UI/Resources/CabDisplay/Nav/`. Zmień wyłącznie własny `STATUS.md` oraz ADR `docs/adr/<numer-od-lidera>-kafel-bialystok-dojlidy-kolonia.md`.
- Poza Gitem: dostarcz `Data/raw/derived/bialystok-dojlidy-kolonia/`, a po opcjonalnym imporcie `game/Assets/_Generated/World/bialystok-dojlidy-kolonia/`. Dowody w `artifacts/bialystok-dojlidy-kolonia/` obejmują sumy SHA, polecenia, czasy i rozmiary, logi testów i raporty szwów. Wspólne katalogi, build_regions, route_links i tile_graph integruje lider.
- Odbiór offline: zgodne bbox i SHA, raster 8192², pełna heightmapa 2049², 64 chunki na tier, skuteczny eksport trasy, brak kolizji na trasie, cztery testy budżetowe zielone, wyniki GIS i szwów z listą wyjątków bazowych. Wynik kontekstowy wymaga zatwierdzenia przez lidera. Odbiór po imporcie: dowód Win64 i przejazd na dostępnych szwach, zgodnie z receptą.
