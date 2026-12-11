# bialystok-bacieczki-lence — nowy kafel Białegostoku

ADR: 0382

Nowy kafel nr 22 na mapie. Fala miejska 3. Odbierz wąs PRG i ciągłość terenu na szwie południowym. Jeżeli graf ma przejazd dla ciężarówki, zweryfikuj go. W razie braku użyj procedury kafla kontekstowego.

- Pole `(-2,2)` na siatce 2048 m. EPSG:2180 bbox `[772875, 599295, 774923, 601343]`. Kotwica `[773899, 600319]`, Z z NMT w PL-EVRF2007-NH.
- Powiat podstawowy `2061`, dodatkowe `2002`. Przecięcie z PRG 0.009646 km². Generuj cały prostokąt, zachowując połączenia dróg poza granicą miasta.
- Główne osie z przypiętego PBF: brak dróg z klas motorway–tertiary w tym polu. Dodatkowe waye klas drogowych w całym polu: 36 (najdłuższe: way 251692362, way 208704164, way 230856006, way 208555568, way 208555585).
- Działka pod zlecenie UNVERIFIED. Priorytetem jest przejazd lub teren kontekstowy. Wjazd ciężarówki, promień skrętu i ograniczenia udokumentuj po porównaniu grafu, aktualnych otwartych danych i ortofoto. Marka w grze jest fikcyjna.

## Punkty szwu do kontroli

Współrzędne E/N mierzone na OSM przed budową. Way ID i punkty pomogą wybrać węzły kontrolne oraz porównać obie jezdnie. Założenie o przejeździe pozostaje UNVERIFIED do czasu odbioru.

| Bok / linia [m] | Sąsiad | Przecięcia głównych osi (E, N) |
|---|---|---|
| N / 601343 | poza zakresem obecnego planu | brak głównych osi w inwentaryzacji. Sprawdź drogi niższych klas |
| E / 774923 | poza zakresem obecnego planu | brak głównych osi w inwentaryzacji. Sprawdź drogi niższych klas |
| S / 599295 | bialystok-bacieczki-polnoc | brak głównych osi w inwentaryzacji. Sprawdź drogi niższych klas |
| W / 772875 | poza zakresem obecnego planu | brak głównych osi w inwentaryzacji. Sprawdź drogi niższych klas |

## Wykonanie

1. Ustaw `$rid = 'bialystok-bacieczki-lence'`. Pracuj w osobnym worktree od bazy przekazanej przez lidera. Przeczytaj `CLAUDE.md`, `docs/owner/AGENT-RULES.md`, `docs/06*` i [PRZEPIS.md](../PRZEPIS.md). Lider zapewnia rejestr oraz prywatny staging i przydziela numer ADR. Wspólne manifesty źródeł i pliki konfiguracji są po stronie lidera.
2. Wykonaj ingest z manifestem → build_region. Jeżeli lider dostarczy zaakceptowany indeks, wybierz offline-index z jego planem. Zapisz pin NMT, `route_endpoints.json` i punkty QA. Wybierz przebieg od szwu po legalnym i przejezdnym ciągu z priorytetu powyżej, potem uruchom `--check-route`.
3. Uruchom `build_world --context --refresh-restrictions` i `export-route` z recepty pod slotem heavy. Uruchom zestaw pomiarów GIS i cztery testy budżetowe. Kolejne testy GIS oraz szwy z dostępnymi sąsiadami są bramką przekazania. Obejrzyj zestawienia ortofoto z geometrią. Gdy zabraknie legalnego połączenia dla trasy kontrolnej, użyj procedury kafla kontekstowego z recepty i oddaj konkretny log błędu do lidera.
4. W opcjonalnym imporcie Win64 weź slot heavy, sprawdź PHONE_RUN, wykonaj VQA High clear/overcast przed i po tam, gdzie istnieje scena bazowa, i obejrzyj PNG. Gdy oddajesz wynik offline, oznacz import i VQA Unity jako oczekujące na odbiór lidera. Polecenia wykonuj na pierwszym planie. WIP i wpis STATUS.md z następną komendą po każdym etapie.

## Pliki i kryterium odbioru

- `Data/regions/bialystok-bacieczki-lence/` (użyj pisowni śledzonej przez Git), w tym `region.yaml`, graf, teren, budynki, ortho, manifest, trasa, restrictions, authored overrides i `generated/` tego kafla.
- Zatwierdź dozwolone manifesty per kafel: `Data/SourceManifests/*bialystok-bacieczki-lence*.json`. Opcjonalne KNAV/KRTG i ich .meta wyłącznie dla tego ID w `game/Assets/_Project/UI/Resources/CabDisplay/Nav/`. Zmień wyłącznie własny `STATUS.md` oraz ADR `docs/adr/<numer-od-lidera>-kafel-bialystok-bacieczki-lence.md`.
- Poza Gitem: dostarcz `Data/raw/derived/bialystok-bacieczki-lence/`, a po opcjonalnym imporcie `game/Assets/_Generated/World/bialystok-bacieczki-lence/`. Dowody w `artifacts/bialystok-bacieczki-lence/` obejmują sumy SHA, polecenia, czasy i rozmiary, logi testów i raporty szwów. Wspólne katalogi, build_regions, route_links i tile_graph integruje lider.
- Odbiór offline: zgodne bbox i SHA, raster 8192², pełna heightmapa 2049², 64 chunki na tier, skuteczny eksport trasy, brak kolizji na trasie, cztery testy budżetowe zielone, wyniki GIS i szwów z listą wyjątków bazowych. Wynik kontekstowy wymaga zatwierdzenia przez lidera. Odbiór po imporcie: dowód Win64 i przejazd na dostępnych szwach, zgodnie z receptą.
