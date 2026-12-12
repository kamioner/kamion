# bialystok-dojlidy-solniczki — odbiór 4 z 5

Kontynuacja planu 1. Sprawdź stan u właściciela pola przed wznowieniem. Nie zakładaj drugiego zlecenia.

Osiedla OSM w luce PRG — Dojlidy Górne.
Ulice w luce — 4 nazw. Długości w kolumnie tego ID w [wykazie](../ulice.csv).

## route_links

Pary z Data/Streaming/route_links.bialystok-candidates.csv. Bok dotyczy pierwszego ID. Sprawdź końce tras i legalność przejazdu przed wpisem lidera do route_links.yaml.

- bialystok-dojlidy-gorne (S) ↔ bialystok-dojlidy-solniczki — UNVERIFIED

ADR: 0380

Nowy kafel nr 20 na mapie planu 1. Fala miejska 3. Odbierz południowy skraj PRG i ciąg Białostockiej. Sprawdź powiązanie z Dojlidami Górnymi.

- Pole `(2,-5)` na siatce 2048 m. EPSG:2180 bbox `[781067, 584959, 783115, 587007]`. Kotwica `[782091, 585983]`, Z z NMT w PL-EVRF2007-NH.
- Powiat podstawowy `2061`, dodatkowe `2002`. Przecięcie z PRG 0.483804 km². Generuj cały prostokąt, zachowując połączenia dróg poza granicą miasta.
- Główne osie z przypiętego PBF: Białostocka, way 256317012, way 1527541345, way 726996804, way 846884972, way 846884971, way 1527541346. Dodatkowe waye klas drogowych w całym polu: 115 (najdłuższe: way 129304686, Wiejska, Leśna, way 209995975, Niewodnica Nargilewska).
- Działka pod zlecenie UNVERIFIED. Priorytetem jest przejazd lub teren kontekstowy. Wjazd ciężarówki, promień skrętu i ograniczenia udokumentuj po porównaniu grafu, aktualnych otwartych danych i ortofoto. Marka w grze jest fikcyjna.

## Punkty szwu do kontroli

Współrzędne E/N mierzone na OSM przed budową. Way ID i punkty pomogą wybrać węzły kontrolne oraz porównać obie jezdnie. Założenie o przejeździe pozostaje UNVERIFIED do czasu odbioru.

| Bok / linia [m] | Sąsiad | Przecięcia głównych osi (E, N) |
|---|---|---|
| N / 587007 | bialystok-dojlidy-gorne | Białostocka [256316807] (781711.55, 587007.00) |
| E / 783115 | poza zakresem obecnego planu | brak głównych osi w inwentaryzacji. Sprawdź drogi niższych klas |
| S / 584959 | poza zakresem obecnego planu | tertiary [1527541345] (782071.37, 584959.00) |
| W / 781067 | poza zakresem obecnego planu | brak głównych osi w inwentaryzacji. Sprawdź drogi niższych klas |

## Wykonanie

1. Ustaw `$rid = 'bialystok-dojlidy-solniczki'`. Pracuj w osobnym worktree od bazy przekazanej przez lidera. Przeczytaj `CLAUDE.md`, `docs/owner/AGENT-RULES.md`, `docs/06*` i [PRZEPIS.md](../../codex-bialystok-plan-s25/PRZEPIS.md). Lider zapewnia rejestr oraz prywatny staging i przydziela numer ADR. Wspólne manifesty źródeł i pliki konfiguracji są po stronie lidera.
2. Wykonaj ingest z manifestem → build_region. Jeżeli lider dostarczy zaakceptowany indeks, wybierz offline-index z jego planem. Zapisz pin NMT, `route_endpoints.json` i punkty QA. Wybierz przebieg od szwu po legalnym i przejezdnym ciągu z priorytetu powyżej, potem uruchom `--check-route`.
3. Uruchom `build_world --context --refresh-restrictions` i `export-route` z recepty pod slotem heavy. Uruchom zestaw pomiarów GIS i cztery testy budżetowe. Kolejne testy GIS oraz szwy z dostępnymi sąsiadami są bramką przekazania. Obejrzyj zestawienia ortofoto z geometrią. Gdy zabraknie legalnego połączenia dla trasy kontrolnej, użyj procedury kafla kontekstowego z recepty i oddaj konkretny log błędu do lidera.
4. W opcjonalnym imporcie Win64 weź slot heavy, sprawdź PHONE_RUN, wykonaj VQA High clear/overcast przed i po tam, gdzie istnieje scena bazowa, i obejrzyj PNG. Gdy oddajesz wynik offline, oznacz import i VQA Unity jako oczekujące na odbiór lidera. Polecenia wykonuj na pierwszym planie. WIP i wpis STATUS.md z następną komendą po każdym etapie.

## Pliki i kryterium odbioru

- `Data/regions/bialystok-dojlidy-solniczki/` (użyj pisowni śledzonej przez Git), w tym `region.yaml`, graf, teren, budynki, ortho, manifest, trasa, restrictions, authored overrides i `generated/` tego kafla.
- Zatwierdź dozwolone manifesty per kafel: `Data/SourceManifests/*bialystok-dojlidy-solniczki*.json`. Opcjonalne KNAV/KRTG i ich .meta wyłącznie dla tego ID w `game/Assets/_Project/UI/Resources/CabDisplay/Nav/`. Zmień wyłącznie własny `STATUS.md` oraz ADR `docs/adr/<numer-od-lidera>-kafel-bialystok-dojlidy-solniczki.md`.
- Poza Gitem: dostarcz `Data/raw/derived/bialystok-dojlidy-solniczki/`, a po opcjonalnym imporcie `game/Assets/_Generated/World/bialystok-dojlidy-solniczki/`. Dowody w `artifacts/bialystok-dojlidy-solniczki/` obejmują sumy SHA, polecenia, czasy i rozmiary, logi testów i raporty szwów. Wspólne katalogi, build_regions, route_links i tile_graph integruje lider.
- Odbiór offline: zgodne bbox i SHA, raster 8192², pełna heightmapa 2049², 64 chunki na tier, skuteczny eksport trasy, brak kolizji na trasie, cztery testy budżetowe zielone, wyniki GIS i szwów z listą wyjątków bazowych. Wynik kontekstowy wymaga zatwierdzenia przez lidera. Odbiór po imporcie: dowód Win64 i przejazd na dostępnych szwach, zgodnie z receptą.
