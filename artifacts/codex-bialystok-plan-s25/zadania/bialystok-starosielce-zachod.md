# bialystok-starosielce-zachod — nowy kafel Białegostoku

ADR: 0369

Nowy kafel nr 9 na mapie. Fala miejska 1. Przedłuż Elewatorską z DW669 i sprawdź dojazd do strefy przemysłowej w rejonie Krupnik.

- Pole `(-3,-2)` na siatce 2048 m. EPSG:2180 bbox `[770827, 591103, 772875, 593151]`. Kotwica `[771851, 592127]`, Z z NMT w PL-EVRF2007-NH.
- Powiat podstawowy `2061`, dodatkowe `2002`. Przecięcie z PRG 1.094267 km². Generuj cały prostokąt, zachowując połączenia dróg poza granicą miasta.
- Główne osie z przypiętego PBF: Szmaragdowa, Kruszewska, Księdza Jerzego Popiełuszki, Elewatorska, Nowosielska, Lipowa, Wodociągowa. Dodatkowe waye klas drogowych w całym polu: 298 (najdłuższe: Świerkowa, Węgierska, Długa, Techniczna, Diamentowa).
- Kandydaci OSM **UNVERIFIED** do przejazdu i fikcyjnego zlecenia: way 215126997 (~191732 m² w polu, punkt 772442/592880), way 196784131 (~24114 m² w polu, punkt 772132/592745), way 339398420 (~23920 m² w polu, punkt 772628/593031). Wjazd ciężarówki, promień skrętu i ograniczenia udokumentuj po porównaniu grafu, aktualnych otwartych danych i ortofoto. Marka w grze jest fikcyjna.

## Punkty szwu do kontroli

Współrzędne E/N mierzone na OSM przed budową. Way ID i punkty pomogą wybrać węzły kontrolne oraz porównać obie jezdnie. Założenie o przejeździe pozostaje UNVERIFIED do czasu odbioru.

| Bok / linia [m] | Sąsiad | Przecięcia głównych osi (E, N) |
|---|---|---|
| N / 593151 | bialystok-porosly | Lipowa [815561371] (771090.84, 593151.00), Elewatorska [793201202] (772511.62, 593151.00) |
| E / 772875 | dw669-starosielce | Nowosielska [236641644] (772875.00, 592187.53), Księdza Jerzego Popiełuszki [345701669] (772875.00, 592663.40) |
| S / 591103 | bialystok-starosielce-klepacze | Wodociągowa [196782691] (772177.44, 591103.00) |
| W / 770827 | poza zakresem obecnego planu | tertiary [1436005247] (770827.00, 592786.31) |

## Wykonanie

1. Ustaw `$rid = 'bialystok-starosielce-zachod'`. Pracuj w osobnym worktree od bazy przekazanej przez lidera. Przeczytaj `CLAUDE.md`, `docs/owner/AGENT-RULES.md`, `docs/06*` i [PRZEPIS.md](../PRZEPIS.md). Lider zapewnia rejestr oraz prywatny staging i przydziela numer ADR. Wspólne manifesty źródeł i pliki konfiguracji są po stronie lidera.
2. Wykonaj ingest z manifestem → build_region. Jeżeli lider dostarczy zaakceptowany indeks, wybierz offline-index z jego planem. Zapisz pin NMT, `route_endpoints.json` i punkty QA. Wybierz przebieg od szwu po legalnym i przejezdnym ciągu z priorytetu powyżej, potem uruchom `--check-route`.
3. Uruchom `build_world --context --refresh-restrictions` i `export-route` z recepty pod slotem heavy. Uruchom zestaw pomiarów GIS i cztery testy budżetowe. Kolejne testy GIS oraz szwy z dostępnymi sąsiadami są bramką przekazania. Obejrzyj zestawienia ortofoto z geometrią. Gdy zabraknie legalnego połączenia dla trasy kontrolnej, użyj procedury kafla kontekstowego z recepty i oddaj konkretny log błędu do lidera.
4. W opcjonalnym imporcie Win64 weź slot heavy, sprawdź PHONE_RUN, wykonaj VQA High clear/overcast przed i po tam, gdzie istnieje scena bazowa, i obejrzyj PNG. Gdy oddajesz wynik offline, oznacz import i VQA Unity jako oczekujące na odbiór lidera. Polecenia wykonuj na pierwszym planie. WIP i wpis STATUS.md z następną komendą po każdym etapie.

## Pliki i kryterium odbioru

- `Data/regions/bialystok-starosielce-zachod/` (użyj pisowni śledzonej przez Git), w tym `region.yaml`, graf, teren, budynki, ortho, manifest, trasa, restrictions, authored overrides i `generated/` tego kafla.
- Zatwierdź dozwolone manifesty per kafel: `Data/SourceManifests/*bialystok-starosielce-zachod*.json`. Opcjonalne KNAV/KRTG i ich .meta wyłącznie dla tego ID w `game/Assets/_Project/UI/Resources/CabDisplay/Nav/`. Zmień wyłącznie własny `STATUS.md` oraz ADR `docs/adr/<numer-od-lidera>-kafel-bialystok-starosielce-zachod.md`.
- Poza Gitem: dostarcz `Data/raw/derived/bialystok-starosielce-zachod/`, a po opcjonalnym imporcie `game/Assets/_Generated/World/bialystok-starosielce-zachod/`. Dowody w `artifacts/bialystok-starosielce-zachod/` obejmują sumy SHA, polecenia, czasy i rozmiary, logi testów i raporty szwów. Wspólne katalogi, build_regions, route_links i tile_graph integruje lider.
- Odbiór offline: zgodne bbox i SHA, raster 8192², pełna heightmapa 2049², 64 chunki na tier, skuteczny eksport trasy, brak kolizji na trasie, cztery testy budżetowe zielone, wyniki GIS i szwów z listą wyjątków bazowych. Wynik kontekstowy wymaga zatwierdzenia przez lidera. Odbiór po imporcie: dowód Win64 i przejazd na dostępnych szwach, zgodnie z receptą.
