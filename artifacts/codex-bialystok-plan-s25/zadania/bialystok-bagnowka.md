# bialystok-bagnowka — nowy kafel Białegostoku

ADR: 0368

Nowy kafel nr 8 na mapie. Fala miejska 1. Sprawdź ciąg Brzechwy i rondo Pasławskiego między Wygodą a wschodnią krawędzią.

- Pole `(2,0)` na siatce 2048 m. EPSG:2180 bbox `[781067, 595199, 783115, 597247]`. Kotwica `[782091, 596223]`, Z z NMT w PL-EVRF2007-NH.
- Powiat podstawowy `2061`, dodatkowe brak. Przecięcie z PRG 4.194304 km². Generuj cały prostokąt, zachowując połączenia dróg poza granicą miasta.
- Główne osie z przypiętego PBF: Józefa Chełmońskiego, Rondo Generała Brygady Stefana Wiktora Pasławskiego, Jana Brzechwy. Dodatkowe waye klas drogowych w całym polu: 286 (najdłuższe: way 200036591, Bagnówka-Kolonia, Jana Krzysztofa Kluka, Łucji Prus, Wiślana).
- Działka pod zlecenie UNVERIFIED. Priorytetem jest przejazd lub teren kontekstowy. Wjazd ciężarówki, promień skrętu i ograniczenia udokumentuj po porównaniu grafu, aktualnych otwartych danych i ortofoto. Marka w grze jest fikcyjna.

## Punkty szwu do kontroli

Współrzędne E/N mierzone na OSM przed budową. Way ID i punkty pomogą wybrać węzły kontrolne oraz porównać obie jezdnie. Założenie o przejeździe pozostaje UNVERIFIED do czasu odbioru.

| Bok / linia [m] | Sąsiad | Przecięcia głównych osi (E, N) |
|---|---|---|
| N / 597247 | dw676-suprasl-02 | brak głównych osi w inwentaryzacji. Sprawdź drogi niższych klas |
| E / 783115 | bialystok-bagnowka-sowlany | brak głównych osi w inwentaryzacji. Sprawdź drogi niższych klas |
| S / 595199 | bialystok-pieczurki | Rondo Generała Brygady Stefana Wiktora Pasławskiego [532791883] (781554.50, 595199.00), Rondo Generała Brygady Stefana Wiktora Pasławskiego [623065485] (781562.25, 595199.00), Jana Brzechwy [542953705] (781569.96, 595199.00) |
| W / 781067 | bialystok-wygoda | Józefa Chełmońskiego [249688956] (781067.00, 595262.24) |

## Wykonanie

1. Ustaw `$rid = 'bialystok-bagnowka'`. Pracuj w osobnym worktree od bazy przekazanej przez lidera. Przeczytaj `CLAUDE.md`, `docs/owner/AGENT-RULES.md`, `docs/06*` i [PRZEPIS.md](../PRZEPIS.md). Lider zapewnia rejestr oraz prywatny staging i przydziela numer ADR. Wspólne manifesty źródeł i pliki konfiguracji są po stronie lidera.
2. Wykonaj ingest z manifestem → build_region. Jeżeli lider dostarczy zaakceptowany indeks, wybierz offline-index z jego planem. Zapisz pin NMT, `route_endpoints.json` i punkty QA. Wybierz przebieg od szwu po legalnym i przejezdnym ciągu z priorytetu powyżej, potem uruchom `--check-route`.
3. Uruchom `build_world --context --refresh-restrictions` i `export-route` z recepty pod slotem heavy. Uruchom zestaw pomiarów GIS i cztery testy budżetowe. Kolejne testy GIS oraz szwy z dostępnymi sąsiadami są bramką przekazania. Obejrzyj zestawienia ortofoto z geometrią. Gdy zabraknie legalnego połączenia dla trasy kontrolnej, użyj procedury kafla kontekstowego z recepty i oddaj konkretny log błędu do lidera.
4. W opcjonalnym imporcie Win64 weź slot heavy, sprawdź PHONE_RUN, wykonaj VQA High clear/overcast przed i po tam, gdzie istnieje scena bazowa, i obejrzyj PNG. Gdy oddajesz wynik offline, oznacz import i VQA Unity jako oczekujące na odbiór lidera. Polecenia wykonuj na pierwszym planie. WIP i wpis STATUS.md z następną komendą po każdym etapie.

## Pliki i kryterium odbioru

- `Data/regions/bialystok-bagnowka/` (użyj pisowni śledzonej przez Git), w tym `region.yaml`, graf, teren, budynki, ortho, manifest, trasa, restrictions, authored overrides i `generated/` tego kafla.
- Zatwierdź dozwolone manifesty per kafel: `Data/SourceManifests/*bialystok-bagnowka*.json`. Opcjonalne KNAV/KRTG i ich .meta wyłącznie dla tego ID w `game/Assets/_Project/UI/Resources/CabDisplay/Nav/`. Zmień wyłącznie własny `STATUS.md` oraz ADR `docs/adr/<numer-od-lidera>-kafel-bialystok-bagnowka.md`.
- Poza Gitem: dostarcz `Data/raw/derived/bialystok-bagnowka/`, a po opcjonalnym imporcie `game/Assets/_Generated/World/bialystok-bagnowka/`. Dowody w `artifacts/bialystok-bagnowka/` obejmują sumy SHA, polecenia, czasy i rozmiary, logi testów i raporty szwów. Wspólne katalogi, build_regions, route_links i tile_graph integruje lider.
- Odbiór offline: zgodne bbox i SHA, raster 8192², pełna heightmapa 2049², 64 chunki na tier, skuteczny eksport trasy, brak kolizji na trasie, cztery testy budżetowe zielone, wyniki GIS i szwów z listą wyjątków bazowych. Wynik kontekstowy wymaga zatwierdzenia przez lidera. Odbiór po imporcie: dowód Win64 i przejazd na dostępnych szwach, zgodnie z receptą.
