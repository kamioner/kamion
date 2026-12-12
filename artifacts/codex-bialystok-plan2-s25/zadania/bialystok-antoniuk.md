# bialystok-antoniuk — odbiór 1 z 5

Kontynuacja planu 1. Sprawdź stan u właściciela pola przed wznowieniem. Nie zakładaj drugiego zlecenia.

Osiedla OSM w luce PRG — Antoniuk, Białostoczek, Centrum, Dziesięciny I, Dziesięciny II, Młodych, Przydworcowe, Wysoki Stoczek.
Ulice w luce — 80 nazw. Długości w kolumnie tego ID w [wykazie](../ulice.csv).

## route_links

Pary z Data/Streaming/route_links.bialystok-candidates.csv. Bok dotyczy pierwszego ID. Sprawdź końce tras i legalność przejazdu przed wpisem lidera do route_links.yaml.

- bialystok-antoniuk (S) ↔ bialystok-bema — UNVERIFIED
- bialystok-antoniuk (N) ↔ bialystok-maczka — UNVERIFIED
- bialystok-antoniuk (E) ↔ bialystok-sienkiewicza — UNVERIFIED
- bialystok-antoniuk (W) ↔ dw669-bacieczki — UNVERIFIED

ADR: 0363

Nowy kafel nr 3 na mapie planu 1. Fala miejska 1. Połącz Hetmańską z Solidarności i Zwycięstwa. Sprawdź styk sąsiednich tras oraz dojazd serwisowy przy kolei.

- Pole `(-1,-1)` na siatce 2048 m. EPSG:2180 bbox `[774923, 593151, 776971, 595199]`. Kotwica `[775947, 594175]`, Z z NMT w PL-EVRF2007-NH.
- Powiat podstawowy `2061`, dodatkowe brak. Przecięcie z PRG 4.194304 km². Generuj cały prostokąt, zachowując połączenia dróg poza granicą miasta.
- Główne osie z przypiętego PBF: Antoniuk Fabryczny, Aleja Solidarności, Wierzbowa, Antoniukowska, Świętokrzyska, Zwycięstwa, Aleja Jana Pawła II. Dodatkowe waye klas drogowych w całym polu: 1034 (najdłuższe: Rzemieślnicza, Ogrodniczki, Cedrowa, Władysława Broniewskiego, way 220799744).
- Kandydaci OSM **UNVERIFIED** do przejazdu i fikcyjnego zlecenia: way 226926361 (~33994 m² w polu, punkt 775308/593276), way 226927104 (~13714 m² w polu, punkt 775000/593186). Wjazd ciężarówki, promień skrętu i ograniczenia udokumentuj po porównaniu grafu, aktualnych otwartych danych i ortofoto. Marka w grze jest fikcyjna.

## Punkty szwu do kontroli

Współrzędne E/N mierzone na OSM przed budową. Way ID i punkty pomogą wybrać węzły kontrolne oraz porównać obie jezdnie. Założenie o przejeździe pozostaje UNVERIFIED do czasu odbioru.

| Bok / linia [m] | Sąsiad | Przecięcia głównych osi (E, N) |
|---|---|---|
| N / 595199 | bialystok-maczka | Generała Józefa Hallera [266056508] (775562.20, 595199.00), Gajowa [270494327] (775704.13, 595199.00), Dziesięciny [270494326] (776049.16, 595199.00), Świętokrzyska [261468005] (776561.92, 595199.00), Świętokrzyska [178877564] (776574.49, 595199.00) |
| E / 776971 | bialystok-sienkiewicza | Świętego Rocha [249806838] (776971.00, 593381.44), secondary_link [54216584] (776971.00, 593631.63), Jana Henryka Dąbrowskiego [623784294] (776971.00, 593656.94), Jana Henryka Dąbrowskiego [691831068] (776971.00, 593669.78), Poleska [307639595] (776971.00, 593820.21), Poleska [665622560] (776971.00, 593822.32), Błogosławionego Księdza Michała Sopoćki [450868489] (776971.00, 594531.83), Błogosławionego Księdza Michała Sopoćki [450868490] (776971.00, 594546.02) |
| S / 593151 | bialystok-bema | Hetmańska [266053349] (775452.94, 593151.00), Hetmańska [266053344] (775463.83, 593151.00), Bohaterów Monte Cassino [1220298765] (776598.76, 593151.00), Bohaterów Monte Cassino [234021284] (776613.73, 593151.00), Kardynała Stefana Wyszyńskiego [1388818682] (776761.59, 593151.00) |
| W / 774923 | dw669-bacieczki | Aleja Jana Pawła II [216995584] (774923.00, 593855.30), Aleja Jana Pawła II [236473211] (774923.00, 593870.20), Aleja Konstytucji 3 Maja [284333917] (774923.00, 594526.09), Aleja Konstytucji 3 Maja [691827809] (774923.00, 594548.24), Antoniuk Fabryczny [240472125] (774923.00, 595092.37), Antoniuk Fabryczny [249732550] (774923.00, 595106.40) |

## Wykonanie

1. Ustaw `$rid = 'bialystok-antoniuk'`. Pracuj w osobnym worktree od bazy przekazanej przez lidera. Przeczytaj `CLAUDE.md`, `docs/owner/AGENT-RULES.md`, `docs/06*` i [PRZEPIS.md](../../codex-bialystok-plan-s25/PRZEPIS.md). Lider zapewnia rejestr oraz prywatny staging i przydziela numer ADR. Wspólne manifesty źródeł i pliki konfiguracji są po stronie lidera.
2. Wykonaj ingest z manifestem → build_region. Jeżeli lider dostarczy zaakceptowany indeks, wybierz offline-index z jego planem. Zapisz pin NMT, `route_endpoints.json` i punkty QA. Wybierz przebieg od szwu po legalnym i przejezdnym ciągu z priorytetu powyżej, potem uruchom `--check-route`.
3. Uruchom `build_world --context --refresh-restrictions` i `export-route` z recepty pod slotem heavy. Uruchom zestaw pomiarów GIS i cztery testy budżetowe. Kolejne testy GIS oraz szwy z dostępnymi sąsiadami są bramką przekazania. Obejrzyj zestawienia ortofoto z geometrią. Gdy zabraknie legalnego połączenia dla trasy kontrolnej, użyj procedury kafla kontekstowego z recepty i oddaj konkretny log błędu do lidera.
4. W opcjonalnym imporcie Win64 weź slot heavy, sprawdź PHONE_RUN, wykonaj VQA High clear/overcast przed i po tam, gdzie istnieje scena bazowa, i obejrzyj PNG. Gdy oddajesz wynik offline, oznacz import i VQA Unity jako oczekujące na odbiór lidera. Polecenia wykonuj na pierwszym planie. WIP i wpis STATUS.md z następną komendą po każdym etapie.

## Pliki i kryterium odbioru

- `Data/regions/bialystok-antoniuk/` (użyj pisowni śledzonej przez Git), w tym `region.yaml`, graf, teren, budynki, ortho, manifest, trasa, restrictions, authored overrides i `generated/` tego kafla.
- Zatwierdź dozwolone manifesty per kafel: `Data/SourceManifests/*bialystok-antoniuk*.json`. Opcjonalne KNAV/KRTG i ich .meta wyłącznie dla tego ID w `game/Assets/_Project/UI/Resources/CabDisplay/Nav/`. Zmień wyłącznie własny `STATUS.md` oraz ADR `docs/adr/<numer-od-lidera>-kafel-bialystok-antoniuk.md`.
- Poza Gitem: dostarcz `Data/raw/derived/bialystok-antoniuk/`, a po opcjonalnym imporcie `game/Assets/_Generated/World/bialystok-antoniuk/`. Dowody w `artifacts/bialystok-antoniuk/` obejmują sumy SHA, polecenia, czasy i rozmiary, logi testów i raporty szwów. Wspólne katalogi, build_regions, route_links i tile_graph integruje lider.
- Odbiór offline: zgodne bbox i SHA, raster 8192², pełna heightmapa 2049², 64 chunki na tier, skuteczny eksport trasy, brak kolizji na trasie, cztery testy budżetowe zielone, wyniki GIS i szwów z listą wyjątków bazowych. Wynik kontekstowy wymaga zatwierdzenia przez lidera. Odbiór po imporcie: dowód Win64 i przejazd na dostępnych szwach, zgodnie z receptą.
