# bialystok-sienkiewicza — nowy kafel Białegostoku

ADR: 0364

Nowy kafel nr 4 na mapie. Fala miejska 1. Połącz Bitwy Białostockiej, al. Piłsudskiego i al. Tysiąclecia PP. Sprawdź przejazd od C do obwodnicy centrum.

- Pole `(0,-1)` na siatce 2048 m. EPSG:2180 bbox `[776971, 593151, 779019, 595199]`. Kotwica `[777995, 594175]`, Z z NMT w PL-EVRF2007-NH.
- Powiat podstawowy `2061`, dodatkowe brak. Przecięcie z PRG 4.194304 km². Generuj cały prostokąt, zachowując połączenia dróg poza granicą miasta.
- Główne osie z przypiętego PBF: Aleja Józefa Piłsudskiego, Poleska, Henryka Sienkiewicza, Aleja Tysiąclecia Państwa Polskiego, Jurowiecka, Radzymińska, Bohaterów Getta. Dodatkowe waye klas drogowych w całym polu: 1366 (najdłuższe: way 177903959, Białostoczek, Kozłowa, Ogrodowa, Przytorowa).
- Kandydaci OSM **UNVERIFIED** do przejazdu i fikcyjnego zlecenia: way 392226308 (~197242 m² w polu, punkt 778522/594897), way 392226374 (~81684 m² w polu, punkt 778904/595084), way 392226375 (~49832 m² w polu, punkt 778295/594904). Wjazd ciężarówki, promień skrętu i ograniczenia udokumentuj po porównaniu grafu, aktualnych otwartych danych i ortofoto. Marka w grze jest fikcyjna.

## Punkty szwu do kontroli

Współrzędne E/N mierzone na OSM przed budową. Way ID i punkty pomogą wybrać węzły kontrolne oraz porównać obie jezdnie. Założenie o przejeździe pozostaje UNVERIFIED do czasu odbioru.

| Bok / linia [m] | Sąsiad | Przecięcia głównych osi (E, N) |
|---|---|---|
| N / 595199 | bialystok-industrial-c | Aleja Tysiąclecia Państwa Polskiego [999223604] (777757.52, 595199.00), Aleja Tysiąclecia Państwa Polskiego [999223599] (777772.07, 595199.00), Bitwy Białostockiej [178208423] (778385.01, 595199.00) |
| E / 779019 | bialystok-bojary | Warszawska [178218020] (779019.00, 593262.30), Słonimska [245296228] (779019.00, 593525.13), Henryka Sienkiewicza [244216847] (779019.00, 594307.25), Henryka Sienkiewicza [237968000] (779019.00, 594319.52), Poleska [1074867098] (779019.00, 594582.44) |
| S / 593151 | bialystok-piaski | Krakowska [254722941] (777341.19, 593151.00), Konstantego Kalinowskiego [249486635] (777449.64, 593151.00), Konstantego Kalinowskiego [183608297] (777482.22, 593151.00), Konstantego Kalinowskiego [23844435] (777824.76, 593151.00), Plac Niezależnego Zrzeszenia Studentów [258699579] (777825.28, 593151.00), Plac Niezależnego Zrzeszenia Studentów [258699581] (777896.79, 593151.00), Legionowa [261468665] (778215.68, 593151.00), Henryka Sienkiewicza [207923556] (778221.91, 593151.00), Legionowa [207923561] (778229.63, 593151.00), Adama Mickiewicza [366671328] (778660.39, 593151.00), Jana Klemensa Branickiego [396566345] (778892.78, 593151.00), Jana Klemensa Branickiego [265888192] (778909.15, 593151.00) |
| W / 776971 | bialystok-antoniuk | Świętego Rocha [249806838] (776971.00, 593381.44), secondary_link [54216584] (776971.00, 593631.63), Jana Henryka Dąbrowskiego [623784294] (776971.00, 593656.94), Jana Henryka Dąbrowskiego [691831068] (776971.00, 593669.78), Poleska [307639595] (776971.00, 593820.21), Poleska [665622560] (776971.00, 593822.32), Błogosławionego Księdza Michała Sopoćki [450868489] (776971.00, 594531.83), Błogosławionego Księdza Michała Sopoćki [450868490] (776971.00, 594546.02) |

## Wykonanie

1. Ustaw `$rid = 'bialystok-sienkiewicza'`. Pracuj w osobnym worktree od bazy przekazanej przez lidera. Przeczytaj `CLAUDE.md`, `docs/owner/AGENT-RULES.md`, `docs/06*` i [PRZEPIS.md](../PRZEPIS.md). Lider zapewnia rejestr oraz prywatny staging i przydziela numer ADR. Wspólne manifesty źródeł i pliki konfiguracji są po stronie lidera.
2. Wykonaj ingest z manifestem → build_region. Jeżeli lider dostarczy zaakceptowany indeks, wybierz offline-index z jego planem. Zapisz pin NMT, `route_endpoints.json` i punkty QA. Wybierz przebieg od szwu po legalnym i przejezdnym ciągu z priorytetu powyżej, potem uruchom `--check-route`.
3. Uruchom `build_world --context --refresh-restrictions` i `export-route` z recepty pod slotem heavy. Uruchom zestaw pomiarów GIS i cztery testy budżetowe. Kolejne testy GIS oraz szwy z dostępnymi sąsiadami są bramką przekazania. Obejrzyj zestawienia ortofoto z geometrią. Gdy zabraknie legalnego połączenia dla trasy kontrolnej, użyj procedury kafla kontekstowego z recepty i oddaj konkretny log błędu do lidera.
4. W opcjonalnym imporcie Win64 weź slot heavy, sprawdź PHONE_RUN, wykonaj VQA High clear/overcast przed i po tam, gdzie istnieje scena bazowa, i obejrzyj PNG. Gdy oddajesz wynik offline, oznacz import i VQA Unity jako oczekujące na odbiór lidera. Polecenia wykonuj na pierwszym planie. WIP i wpis STATUS.md z następną komendą po każdym etapie.

## Pliki i kryterium odbioru

- `Data/regions/bialystok-sienkiewicza/` (użyj pisowni śledzonej przez Git), w tym `region.yaml`, graf, teren, budynki, ortho, manifest, trasa, restrictions, authored overrides i `generated/` tego kafla.
- Zatwierdź dozwolone manifesty per kafel: `Data/SourceManifests/*bialystok-sienkiewicza*.json`. Opcjonalne KNAV/KRTG i ich .meta wyłącznie dla tego ID w `game/Assets/_Project/UI/Resources/CabDisplay/Nav/`. Zmień wyłącznie własny `STATUS.md` oraz ADR `docs/adr/<numer-od-lidera>-kafel-bialystok-sienkiewicza.md`.
- Poza Gitem: dostarcz `Data/raw/derived/bialystok-sienkiewicza/`, a po opcjonalnym imporcie `game/Assets/_Generated/World/bialystok-sienkiewicza/`. Dowody w `artifacts/bialystok-sienkiewicza/` obejmują sumy SHA, polecenia, czasy i rozmiary, logi testów i raporty szwów. Wspólne katalogi, build_regions, route_links i tile_graph integruje lider.
- Odbiór offline: zgodne bbox i SHA, raster 8192², pełna heightmapa 2049², 64 chunki na tier, skuteczny eksport trasy, brak kolizji na trasie, cztery testy budżetowe zielone, wyniki GIS i szwów z listą wyjątków bazowych. Wynik kontekstowy wymaga zatwierdzenia przez lidera. Odbiór po imporcie: dowód Win64 i przejazd na dostępnych szwach, zgodnie z receptą.
