# bialystok-starosielce-klepacze — odbiór 5 z 5

Kontynuacja planu 1. Sprawdź stan u właściciela pola przed wznowieniem. Nie zakładaj drugiego zlecenia.

Osiedla OSM w luce PRG — Starosielce.
Ulice w luce — 1 nazw. Długości w kolumnie tego ID w [wykazie](../ulice.csv).

## route_links

Pary z Data/Streaming/route_links.bialystok-candidates.csv. Bok dotyczy pierwszego ID. Sprawdź końce tras i legalność przejazdu przed wpisem lidera do route_links.yaml.

- bialystok-starosielce-klepacze (N) ↔ bialystok-starosielce-zachod — UNVERIFIED
- bialystok-starosielce-klepacze (E) ↔ dw669-paderewskiego — UNVERIFIED

ADR: 0381

Nowy kafel nr 21 na mapie planu 1. Fala miejska 3. Odbierz mały narożnik PRG i ewentualne przejazdy po całym polu na grafie Niewodnicka–Kolejowa.

- Pole `(-3,-3)` na siatce 2048 m. EPSG:2180 bbox `[770827, 589055, 772875, 591103]`. Kotwica `[771851, 590079]`, Z z NMT w PL-EVRF2007-NH.
- Powiat podstawowy `2061`, dodatkowe `2002`. Przecięcie z PRG 0.004535 km². Generuj cały prostokąt, zachowując połączenia dróg poza granicą miasta.
- Główne osie z przypiętego PBF: Niewodnicka, Wodociągowa, Kolejowa, way 956315234, way 956315235. Dodatkowe waye klas drogowych w całym polu: 88 (najdłuższe: Polna, Piaskowa, Myśliwska, Cicha).
- Działka pod zlecenie UNVERIFIED. Priorytetem jest przejazd lub teren kontekstowy. Wjazd ciężarówki, promień skrętu i ograniczenia udokumentuj po porównaniu grafu, aktualnych otwartych danych i ortofoto. Marka w grze jest fikcyjna.

## Punkty szwu do kontroli

Współrzędne E/N mierzone na OSM przed budową. Way ID i punkty pomogą wybrać węzły kontrolne oraz porównać obie jezdnie. Założenie o przejeździe pozostaje UNVERIFIED do czasu odbioru.

| Bok / linia [m] | Sąsiad | Przecięcia głównych osi (E, N) |
|---|---|---|
| N / 591103 | bialystok-starosielce-zachod | Wodociągowa [196782691] (772177.44, 591103.00) |
| E / 772875 | dw669-paderewskiego | Kolejowa [322857121] (772875.00, 589968.54), Niewodnicka [1442577506] (772875.00, 590550.55) |
| S / 589055 | poza zakresem obecnego planu | Niewodnicka [239913129] (771772.40, 589055.00) |
| W / 770827 | poza zakresem obecnego planu | brak głównych osi w inwentaryzacji. Sprawdź drogi niższych klas |

## Wykonanie

1. Ustaw `$rid = 'bialystok-starosielce-klepacze'`. Pracuj w osobnym worktree od bazy przekazanej przez lidera. Przeczytaj `CLAUDE.md`, `docs/owner/AGENT-RULES.md`, `docs/06*` i [PRZEPIS.md](../../codex-bialystok-plan-s25/PRZEPIS.md). Lider zapewnia rejestr oraz prywatny staging i przydziela numer ADR. Wspólne manifesty źródeł i pliki konfiguracji są po stronie lidera.
2. Wykonaj ingest z manifestem → build_region. Jeżeli lider dostarczy zaakceptowany indeks, wybierz offline-index z jego planem. Zapisz pin NMT, `route_endpoints.json` i punkty QA. Wybierz przebieg od szwu po legalnym i przejezdnym ciągu z priorytetu powyżej, potem uruchom `--check-route`.
3. Uruchom `build_world --context --refresh-restrictions` i `export-route` z recepty pod slotem heavy. Uruchom zestaw pomiarów GIS i cztery testy budżetowe. Kolejne testy GIS oraz szwy z dostępnymi sąsiadami są bramką przekazania. Obejrzyj zestawienia ortofoto z geometrią. Gdy zabraknie legalnego połączenia dla trasy kontrolnej, użyj procedury kafla kontekstowego z recepty i oddaj konkretny log błędu do lidera.
4. W opcjonalnym imporcie Win64 weź slot heavy, sprawdź PHONE_RUN, wykonaj VQA High clear/overcast przed i po tam, gdzie istnieje scena bazowa, i obejrzyj PNG. Gdy oddajesz wynik offline, oznacz import i VQA Unity jako oczekujące na odbiór lidera. Polecenia wykonuj na pierwszym planie. WIP i wpis STATUS.md z następną komendą po każdym etapie.

## Pliki i kryterium odbioru

- `Data/regions/bialystok-starosielce-klepacze/` (użyj pisowni śledzonej przez Git), w tym `region.yaml`, graf, teren, budynki, ortho, manifest, trasa, restrictions, authored overrides i `generated/` tego kafla.
- Zatwierdź dozwolone manifesty per kafel: `Data/SourceManifests/*bialystok-starosielce-klepacze*.json`. Opcjonalne KNAV/KRTG i ich .meta wyłącznie dla tego ID w `game/Assets/_Project/UI/Resources/CabDisplay/Nav/`. Zmień wyłącznie własny `STATUS.md` oraz ADR `docs/adr/<numer-od-lidera>-kafel-bialystok-starosielce-klepacze.md`.
- Poza Gitem: dostarcz `Data/raw/derived/bialystok-starosielce-klepacze/`, a po opcjonalnym imporcie `game/Assets/_Generated/World/bialystok-starosielce-klepacze/`. Dowody w `artifacts/bialystok-starosielce-klepacze/` obejmują sumy SHA, polecenia, czasy i rozmiary, logi testów i raporty szwów. Wspólne katalogi, build_regions, route_links i tile_graph integruje lider.
- Odbiór offline: zgodne bbox i SHA, raster 8192², pełna heightmapa 2049², 64 chunki na tier, skuteczny eksport trasy, brak kolizji na trasie, cztery testy budżetowe zielone, wyniki GIS i szwów z listą wyjątków bazowych. Wynik kontekstowy wymaga zatwierdzenia przez lidera. Odbiór po imporcie: dowód Win64 i przejazd na dostępnych szwach, zgodnie z receptą.
