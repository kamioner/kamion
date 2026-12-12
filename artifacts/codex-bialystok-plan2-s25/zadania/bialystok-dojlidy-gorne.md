# bialystok-dojlidy-gorne — odbiór 3 z 5

Kontynuacja planu 1. Sprawdź stan u właściciela pola przed wznowieniem. Nie zakładaj drugiego zlecenia.

Osiedla OSM w luce PRG — Dojlidy, Dojlidy Górne.
Ulice w luce — 69 nazw. Długości w kolumnie tego ID w [wykazie](../ulice.csv).

## route_links

Pary z Data/Streaming/route_links.bialystok-candidates.csv. Bok dotyczy pierwszego ID. Sprawdź końce tras i legalność przejazdu przed wpisem lidera do route_links.yaml.

- bialystok-dojlidy-gorne (W) ↔ bialystok-dojlidy-izabelin — UNVERIFIED
- bialystok-dojlidy-gorne (N) ↔ bialystok-dojlidy-kolonia — UNVERIFIED
- bialystok-dojlidy-gorne (S) ↔ bialystok-dojlidy-solniczki — UNVERIFIED
- bialystok-dojlidy-gorne (E) ↔ bialystok-dojlidy-zabludowska — UNVERIFIED

ADR: 0370

Nowy kafel nr 10 na mapie planu 1. Fala miejska 2. Odbierz Dojlidy Górne, Brzoskwiniową, Olmoncką i połączenie z Mickiewicza. Sprawdź przejezdny wylot na południe.

- Pole `(2,-4)` na siatce 2048 m. EPSG:2180 bbox `[781067, 587007, 783115, 589055]`. Kotwica `[782091, 588031]`, Z z NMT w PL-EVRF2007-NH.
- Powiat podstawowy `2061`, dodatkowe `2002`. Przecięcie z PRG 3.305619 km². Generuj cały prostokąt, zachowując połączenia dróg poza granicą miasta.
- Główne osie z przypiętego PBF: way 47999634, Brzoskwiniowa, Dojlidy Górne, Olmoncka, Adama Mickiewicza, Białostocka. Dodatkowe waye klas drogowych w całym polu: 217 (najdłuższe: Dojlidy Górne, Brzoskwiniowa, Halicka, Daliowa, Solnicka).
- Działka pod zlecenie UNVERIFIED. Priorytetem jest przejazd lub teren kontekstowy. Wjazd ciężarówki, promień skrętu i ograniczenia udokumentuj po porównaniu grafu, aktualnych otwartych danych i ortofoto. Marka w grze jest fikcyjna.

## Punkty szwu do kontroli

Współrzędne E/N mierzone na OSM przed budową. Way ID i punkty pomogą wybrać węzły kontrolne oraz porównać obie jezdnie. Założenie o przejeździe pozostaje UNVERIFIED do czasu odbioru.

| Bok / linia [m] | Sąsiad | Przecięcia głównych osi (E, N) |
|---|---|---|
| N / 589055 | bialystok-dojlidy-kolonia | Dojlidy Górne [349660706] (781854.48, 589055.00) |
| E / 783115 | bialystok-dojlidy-zabludowska | brak głównych osi w inwentaryzacji. Sprawdź drogi niższych klas |
| S / 587007 | bialystok-dojlidy-solniczki | Białostocka [256316807] (781711.55, 587007.00) |
| W / 781067 | bialystok-dojlidy-izabelin | Olmoncka [208415200] (781067.00, 588000.10), Adama Mickiewicza [977514049] (781067.00, 588332.80) |

## Wykonanie

1. Ustaw `$rid = 'bialystok-dojlidy-gorne'`. Pracuj w osobnym worktree od bazy przekazanej przez lidera. Przeczytaj `CLAUDE.md`, `docs/owner/AGENT-RULES.md`, `docs/06*` i [PRZEPIS.md](../../codex-bialystok-plan-s25/PRZEPIS.md). Lider zapewnia rejestr oraz prywatny staging i przydziela numer ADR. Wspólne manifesty źródeł i pliki konfiguracji są po stronie lidera.
2. Wykonaj ingest z manifestem → build_region. Jeżeli lider dostarczy zaakceptowany indeks, wybierz offline-index z jego planem. Zapisz pin NMT, `route_endpoints.json` i punkty QA. Wybierz przebieg od szwu po legalnym i przejezdnym ciągu z priorytetu powyżej, potem uruchom `--check-route`.
3. Uruchom `build_world --context --refresh-restrictions` i `export-route` z recepty pod slotem heavy. Uruchom zestaw pomiarów GIS i cztery testy budżetowe. Kolejne testy GIS oraz szwy z dostępnymi sąsiadami są bramką przekazania. Obejrzyj zestawienia ortofoto z geometrią. Gdy zabraknie legalnego połączenia dla trasy kontrolnej, użyj procedury kafla kontekstowego z recepty i oddaj konkretny log błędu do lidera.
4. W opcjonalnym imporcie Win64 weź slot heavy, sprawdź PHONE_RUN, wykonaj VQA High clear/overcast przed i po tam, gdzie istnieje scena bazowa, i obejrzyj PNG. Gdy oddajesz wynik offline, oznacz import i VQA Unity jako oczekujące na odbiór lidera. Polecenia wykonuj na pierwszym planie. WIP i wpis STATUS.md z następną komendą po każdym etapie.

## Pliki i kryterium odbioru

- `Data/regions/bialystok-dojlidy-gorne/` (użyj pisowni śledzonej przez Git), w tym `region.yaml`, graf, teren, budynki, ortho, manifest, trasa, restrictions, authored overrides i `generated/` tego kafla.
- Zatwierdź dozwolone manifesty per kafel: `Data/SourceManifests/*bialystok-dojlidy-gorne*.json`. Opcjonalne KNAV/KRTG i ich .meta wyłącznie dla tego ID w `game/Assets/_Project/UI/Resources/CabDisplay/Nav/`. Zmień wyłącznie własny `STATUS.md` oraz ADR `docs/adr/<numer-od-lidera>-kafel-bialystok-dojlidy-gorne.md`.
- Poza Gitem: dostarcz `Data/raw/derived/bialystok-dojlidy-gorne/`, a po opcjonalnym imporcie `game/Assets/_Generated/World/bialystok-dojlidy-gorne/`. Dowody w `artifacts/bialystok-dojlidy-gorne/` obejmują sumy SHA, polecenia, czasy i rozmiary, logi testów i raporty szwów. Wspólne katalogi, build_regions, route_links i tile_graph integruje lider.
- Odbiór offline: zgodne bbox i SHA, raster 8192², pełna heightmapa 2049², 64 chunki na tier, skuteczny eksport trasy, brak kolizji na trasie, cztery testy budżetowe zielone, wyniki GIS i szwów z listą wyjątków bazowych. Wynik kontekstowy wymaga zatwierdzenia przez lidera. Odbiór po imporcie: dowód Win64 i przejazd na dostępnych szwach, zgodnie z receptą.
