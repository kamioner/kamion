# dw676-suprasl-01 — uzupełnienie definicji DW676

ADR: 0383

Zlecenie etapu 4. Lider powinien przypisać jednego wykonawcę także w kolejce DW676. Od Wygody do kolejnego pola DW676. Sprawdź obie jezdnie i rondo turbinowe 513377576 zgodnie z planem etapu 4.

- Pole `(1,1)` na siatce 2048 m. EPSG:2180 bbox `[779019, 597247, 781067, 599295]`. Kotwica `[780043, 598271]`, Z z NMT w PL-EVRF2007-NH.
- Powiat podstawowy `2061`, dodatkowe `2002`. Przecięcie z PRG 2.319379 km². Generuj cały prostokąt, zachowując połączenia dróg poza granicą miasta.
- Główne osie z przypiętego PBF: Władysława Wysockiego, Białostocka, Bolesława Krzywoustego, Władysława Raginisa. Dodatkowe waye klas drogowych w całym polu: 142 (najdłuższe: Skrzatów, way 229271473, Nadawki, way 275335220, way 303916251).
- Kandydaci OSM **UNVERIFIED** do przejazdu i fikcyjnego zlecenia: way 236399421 (~186941 m² w polu, punkt 779823/597943). Wjazd ciężarówki, promień skrętu i ograniczenia udokumentuj po porównaniu grafu, aktualnych otwartych danych i ortofoto. Marka w grze jest fikcyjna.

## Punkty szwu do kontroli

Współrzędne E/N mierzone na OSM przed budową. Way ID i punkty pomogą wybrać węzły kontrolne oraz porównać obie jezdnie. Założenie o przejeździe pozostaje UNVERIFIED do czasu odbioru.

| Bok / linia [m] | Sąsiad | Przecięcia głównych osi (E, N) |
|---|---|---|
| N / 599295 | poza zakresem obecnego planu | Białostocka [41532612] (779768.78, 599295.00) |
| E / 781067 | dw676-suprasl-02 | Władysława Raginisa [1328547583] (781067.00, 597297.56), Władysława Raginisa [249686131] (781067.00, 597313.22) |
| S / 597247 | bialystok-wygoda | Władysława Wysockiego [672184936] (779715.22, 597247.00), Władysława Wysockiego [634965587] (779723.97, 597247.00), Bolesława Krzywoustego [264218019] (779902.31, 597247.00), Bolesława Krzywoustego [1174569458] (779920.06, 597247.00), Władysława Raginisa [249686131] (780989.18, 597247.00), Władysława Raginisa [1225165147] (781007.58, 597247.00) |
| W / 779019 | dk8-wasilkow-01 | brak głównych osi w inwentaryzacji. Sprawdź drogi niższych klas |

## Wykonanie

1. Ustaw `$rid = 'dw676-suprasl-01'`. Pracuj w osobnym worktree od bazy przekazanej przez lidera. Przeczytaj `CLAUDE.md`, `docs/owner/AGENT-RULES.md`, `docs/06*` i [PRZEPIS.md](../PRZEPIS.md). Lider zapewnia rejestr oraz prywatny staging i przydziela numer ADR. Wspólne manifesty źródeł i pliki konfiguracji są po stronie lidera.
2. Użyj komend offline dla Data/Plans/d67-etap4 i skontroluj arkusze na obu szwach. Zapisz pin NMT, `route_endpoints.json` i punkty QA. Wybierz przebieg od szwu po legalnym i przejezdnym ciągu z priorytetu powyżej, potem uruchom `--check-route`.
3. Uruchom `build_world --context --refresh-restrictions` i `export-route` z recepty pod slotem heavy. Uruchom zestaw pomiarów GIS i cztery testy budżetowe. Kolejne testy GIS oraz szwy z dostępnymi sąsiadami są bramką przekazania. Obejrzyj zestawienia ortofoto z geometrią. Gdy zabraknie legalnego połączenia dla trasy kontrolnej, użyj procedury kafla kontekstowego z recepty i oddaj konkretny log błędu do lidera.
4. W opcjonalnym imporcie Win64 weź slot heavy, sprawdź PHONE_RUN, wykonaj VQA High clear/overcast przed i po tam, gdzie istnieje scena bazowa, i obejrzyj PNG. Gdy oddajesz wynik offline, oznacz import i VQA Unity jako oczekujące na odbiór lidera. Polecenia wykonuj na pierwszym planie. WIP i wpis STATUS.md z następną komendą po każdym etapie.

## Pliki i kryterium odbioru

- `Data/regions/dw676-suprasl-01/` (użyj pisowni śledzonej przez Git), w tym `region.yaml`, graf, teren, budynki, ortho, manifest, trasa, restrictions, authored overrides i `generated/` tego kafla.
- Zatwierdź dozwolone manifesty per kafel: `Data/SourceManifests/*dw676-suprasl-01*.json`. Opcjonalne KNAV/KRTG i ich .meta wyłącznie dla tego ID w `game/Assets/_Project/UI/Resources/CabDisplay/Nav/`. Zmień wyłącznie własny `STATUS.md` oraz ADR `docs/adr/<numer-od-lidera>-kafel-dw676-suprasl-01.md`.
- Poza Gitem: dostarcz `Data/raw/derived/dw676-suprasl-01/`, a po opcjonalnym imporcie `game/Assets/_Generated/World/dw676-suprasl-01/`. Dowody w `artifacts/dw676-suprasl-01/` obejmują sumy SHA, polecenia, czasy i rozmiary, logi testów i raporty szwów. Wspólne katalogi, build_regions, route_links i tile_graph integruje lider.
- Odbiór offline: zgodne bbox i SHA, raster 8192², pełna heightmapa 2049², 64 chunki na tier, skuteczny eksport trasy, brak kolizji na trasie, cztery testy budżetowe zielone, wyniki GIS i szwów z listą wyjątków bazowych. Wynik kontekstowy wymaga zatwierdzenia przez lidera. Odbiór po imporcie: dowód Win64 i przejazd na dostępnych szwach, zgodnie z receptą.
