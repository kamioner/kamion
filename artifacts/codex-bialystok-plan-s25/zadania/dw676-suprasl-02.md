# dw676-suprasl-02 — uzupełnienie definicji DW676

ADR: 0384

Zlecenie etapu 4. Lider powinien przypisać jednego wykonawcę także w kolejce DW676. Kontynuuj DW676 między Jaroszówką a Ogrodniczkami. Potwierdź przejezdność pary szwów W/E, w tym przecięcia łącznic.

- Pole `(2,1)` na siatce 2048 m. EPSG:2180 bbox `[781067, 597247, 783115, 599295]`. Kotwica `[782091, 598271]`, Z z NMT w PL-EVRF2007-NH.
- Powiat podstawowy `2061`, dodatkowe `2002`. Przecięcie z PRG 0.580036 km². Generuj cały prostokąt, zachowując połączenia dróg poza granicą miasta.
- Główne osie z przypiętego PBF: 676, Władysława Raginisa, Supraślska, Rondo Janusza Kochana. Dodatkowe waye klas drogowych w całym polu: 234 (najdłuższe: Supraślska, Sadzawki, Niemeńska, way 755592694).
- Działka pod zlecenie UNVERIFIED. Priorytetem jest przejazd lub teren kontekstowy. Wjazd ciężarówki, promień skrętu i ograniczenia udokumentuj po porównaniu grafu, aktualnych otwartych danych i ortofoto. Marka w grze jest fikcyjna.

## Punkty szwu do kontroli

Współrzędne E/N mierzone na OSM przed budową. Way ID i punkty pomogą wybrać węzły kontrolne oraz porównać obie jezdnie. Założenie o przejeździe pozostaje UNVERIFIED do czasu odbioru.

| Bok / linia [m] | Sąsiad | Przecięcia głównych osi (E, N) |
|---|---|---|
| N / 599295 | poza zakresem obecnego planu | brak głównych osi w inwentaryzacji. Sprawdź drogi niższych klas |
| E / 783115 | dw676-suprasl-03 | 676 [518601635] (783115.00, 598880.29), 676 [674080046] (783115.00, 598895.08) |
| S / 597247 | bialystok-bagnowka | brak głównych osi w inwentaryzacji. Sprawdź drogi niższych klas |
| W / 781067 | dw676-suprasl-01 | Władysława Raginisa [1328547583] (781067.00, 597297.56), Władysława Raginisa [249686131] (781067.00, 597313.22) |

## Wykonanie

1. Ustaw `$rid = 'dw676-suprasl-02'`. Pracuj w osobnym worktree od bazy przekazanej przez lidera. Przeczytaj `CLAUDE.md`, `docs/owner/AGENT-RULES.md`, `docs/06*` i [PRZEPIS.md](../PRZEPIS.md). Lider zapewnia rejestr oraz prywatny staging i przydziela numer ADR. Wspólne manifesty źródeł i pliki konfiguracji są po stronie lidera.
2. Użyj komend offline dla Data/Plans/d67-etap4 i skontroluj arkusze na obu szwach. Zapisz pin NMT, `route_endpoints.json` i punkty QA. Wybierz przebieg od szwu po legalnym i przejezdnym ciągu z priorytetu powyżej, potem uruchom `--check-route`.
3. Uruchom `build_world --context --refresh-restrictions` i `export-route` z recepty pod slotem heavy. Uruchom zestaw pomiarów GIS i cztery testy budżetowe. Kolejne testy GIS oraz szwy z dostępnymi sąsiadami są bramką przekazania. Obejrzyj zestawienia ortofoto z geometrią. Gdy zabraknie legalnego połączenia dla trasy kontrolnej, użyj procedury kafla kontekstowego z recepty i oddaj konkretny log błędu do lidera.
4. W opcjonalnym imporcie Win64 weź slot heavy, sprawdź PHONE_RUN, wykonaj VQA High clear/overcast przed i po tam, gdzie istnieje scena bazowa, i obejrzyj PNG. Gdy oddajesz wynik offline, oznacz import i VQA Unity jako oczekujące na odbiór lidera. Polecenia wykonuj na pierwszym planie. WIP i wpis STATUS.md z następną komendą po każdym etapie.

## Pliki i kryterium odbioru

- `Data/regions/dw676-suprasl-02/` (użyj pisowni śledzonej przez Git), w tym `region.yaml`, graf, teren, budynki, ortho, manifest, trasa, restrictions, authored overrides i `generated/` tego kafla.
- Zatwierdź dozwolone manifesty per kafel: `Data/SourceManifests/*dw676-suprasl-02*.json`. Opcjonalne KNAV/KRTG i ich .meta wyłącznie dla tego ID w `game/Assets/_Project/UI/Resources/CabDisplay/Nav/`. Zmień wyłącznie własny `STATUS.md` oraz ADR `docs/adr/<numer-od-lidera>-kafel-dw676-suprasl-02.md`.
- Poza Gitem: dostarcz `Data/raw/derived/dw676-suprasl-02/`, a po opcjonalnym imporcie `game/Assets/_Generated/World/dw676-suprasl-02/`. Dowody w `artifacts/dw676-suprasl-02/` obejmują sumy SHA, polecenia, czasy i rozmiary, logi testów i raporty szwów. Wspólne katalogi, build_regions, route_links i tile_graph integruje lider.
- Odbiór offline: zgodne bbox i SHA, raster 8192², pełna heightmapa 2049², 64 chunki na tier, skuteczny eksport trasy, brak kolizji na trasie, cztery testy budżetowe zielone, wyniki GIS i szwów z listą wyjątków bazowych. Wynik kontekstowy wymaga zatwierdzenia przez lidera. Odbiór po imporcie: dowód Win64 i przejazd na dostępnych szwach, zgodnie z receptą.
