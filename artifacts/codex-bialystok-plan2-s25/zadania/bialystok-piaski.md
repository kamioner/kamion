# bialystok-piaski — odbiór 2 z 5

Kontynuacja planu 1. Sprawdź stan u właściciela pola przed wznowieniem. Nie zakładaj drugiego zlecenia.

Osiedla OSM w luce PRG — Bema, Bojary, Centrum, Kawaleryjskie, Mickiewicza, Piaski, Przydworcowe.
Ulice w luce — 98 nazw. Długości w kolumnie tego ID w [wykazie](../ulice.csv).

## route_links

Pary z Data/Streaming/route_links.bialystok-candidates.csv. Bok dotyczy pierwszego ID. Sprawdź końce tras i legalność przejazdu przed wpisem lidera do route_links.yaml.

- bialystok-bema (E) ↔ bialystok-piaski — UNVERIFIED
- bialystok-krywlany (N) ↔ bialystok-piaski — UNVERIFIED
- bialystok-mickiewicza (W) ↔ bialystok-piaski — UNVERIFIED
- bialystok-piaski (N) ↔ bialystok-sienkiewicza — UNVERIFIED

ADR: 0366

Nowy kafel nr 6 na mapie planu 1. Fala miejska 1. Domknij Kopernika–Zwierzyniecką oraz 11 Listopada. Odbierz węzły i ograniczenia ruchu ciężkiego.

- Pole `(0,-2)` na siatce 2048 m. EPSG:2180 bbox `[776971, 591103, 779019, 593151]`. Kotwica `[777995, 592127]`, Z z NMT w PL-EVRF2007-NH.
- Powiat podstawowy `2061`, dodatkowe brak. Przecięcie z PRG 4.194304 km². Generuj cały prostokąt, zachowując połączenia dróg poza granicą miasta.
- Główne osie z przypiętego PBF: Zwierzyniecka, Wiejska, Prezydenta Ryszarda Kaczorowskiego, 11 Listopada, Kardynała Stefana Wyszyńskiego, Legionowa, Marii Skłodowskiej-Curie. Dodatkowe waye klas drogowych w całym polu: 1045 (najdłuższe: Młynowa, Podleśna, Wesoła, Akademicka, Świerkowa).
- Kandydaci OSM **UNVERIFIED** do przejazdu i fikcyjnego zlecenia: way 389182333 (~12478 m² w polu, punkt 777021/591664). Wjazd ciężarówki, promień skrętu i ograniczenia udokumentuj po porównaniu grafu, aktualnych otwartych danych i ortofoto. Marka w grze jest fikcyjna.

## Punkty szwu do kontroli

Współrzędne E/N mierzone na OSM przed budową. Way ID i punkty pomogą wybrać węzły kontrolne oraz porównać obie jezdnie. Założenie o przejeździe pozostaje UNVERIFIED do czasu odbioru.

| Bok / linia [m] | Sąsiad | Przecięcia głównych osi (E, N) |
|---|---|---|
| N / 593151 | bialystok-sienkiewicza | Krakowska [254722941] (777341.19, 593151.00), Konstantego Kalinowskiego [249486635] (777449.64, 593151.00), Konstantego Kalinowskiego [183608297] (777482.22, 593151.00), Konstantego Kalinowskiego [23844435] (777824.76, 593151.00), Plac Niezależnego Zrzeszenia Studentów [258699579] (777825.28, 593151.00), Plac Niezależnego Zrzeszenia Studentów [258699581] (777896.79, 593151.00), Legionowa [261468665] (778215.68, 593151.00), Henryka Sienkiewicza [207923556] (778221.91, 593151.00), Legionowa [207923561] (778229.63, 593151.00), Adama Mickiewicza [366671328] (778660.39, 593151.00), Jana Klemensa Branickiego [396566345] (778892.78, 593151.00), Jana Klemensa Branickiego [265888192] (778909.15, 593151.00) |
| E / 779019 | bialystok-mickiewicza | Zwierzyniecka [355159744] (779019.00, 591647.18), Świętego Ojca Pio [249649188] (779019.00, 591904.26), Świętego Ojca Pio [44838273] (779019.00, 591925.45), Adama Mickiewicza [269082360] (779019.00, 592489.90), Adama Mickiewicza [1563021879] (779019.00, 592508.96), Świętojańska [216684732] (779019.00, 592825.92), Jana Klemensa Branickiego [261469213] (779019.00, 593022.18), Jana Klemensa Branickiego [572651593] (779019.00, 593038.90) |
| S / 591103 | bialystok-krywlany | Wiejska [303977282] (777435.01, 591103.00), Wiejska [86040772] (777451.30, 591103.00), 11 Listopada [1019693866] (777926.88, 591103.00) |
| W / 776971 | bialystok-bema | Pogodna [55805648] (776971.00, 591498.90), Mikołaja Kopernika [249649182] (776971.00, 592255.31), Mikołaja Kopernika [1447105901] (776971.00, 592270.41), Kardynała Stefana Wyszyńskiego [1388818683] (776971.00, 592940.48) |

## Wykonanie

1. Ustaw `$rid = 'bialystok-piaski'`. Pracuj w osobnym worktree od bazy przekazanej przez lidera. Przeczytaj `CLAUDE.md`, `docs/owner/AGENT-RULES.md`, `docs/06*` i [PRZEPIS.md](../../codex-bialystok-plan-s25/PRZEPIS.md). Lider zapewnia rejestr oraz prywatny staging i przydziela numer ADR. Wspólne manifesty źródeł i pliki konfiguracji są po stronie lidera.
2. Wykonaj ingest z manifestem → build_region. Jeżeli lider dostarczy zaakceptowany indeks, wybierz offline-index z jego planem. Zapisz pin NMT, `route_endpoints.json` i punkty QA. Wybierz przebieg od szwu po legalnym i przejezdnym ciągu z priorytetu powyżej, potem uruchom `--check-route`.
3. Uruchom `build_world --context --refresh-restrictions` i `export-route` z recepty pod slotem heavy. Uruchom zestaw pomiarów GIS i cztery testy budżetowe. Kolejne testy GIS oraz szwy z dostępnymi sąsiadami są bramką przekazania. Obejrzyj zestawienia ortofoto z geometrią. Gdy zabraknie legalnego połączenia dla trasy kontrolnej, użyj procedury kafla kontekstowego z recepty i oddaj konkretny log błędu do lidera.
4. W opcjonalnym imporcie Win64 weź slot heavy, sprawdź PHONE_RUN, wykonaj VQA High clear/overcast przed i po tam, gdzie istnieje scena bazowa, i obejrzyj PNG. Gdy oddajesz wynik offline, oznacz import i VQA Unity jako oczekujące na odbiór lidera. Polecenia wykonuj na pierwszym planie. WIP i wpis STATUS.md z następną komendą po każdym etapie.

## Pliki i kryterium odbioru

- `Data/regions/bialystok-piaski/` (użyj pisowni śledzonej przez Git), w tym `region.yaml`, graf, teren, budynki, ortho, manifest, trasa, restrictions, authored overrides i `generated/` tego kafla.
- Zatwierdź dozwolone manifesty per kafel: `Data/SourceManifests/*bialystok-piaski*.json`. Opcjonalne KNAV/KRTG i ich .meta wyłącznie dla tego ID w `game/Assets/_Project/UI/Resources/CabDisplay/Nav/`. Zmień wyłącznie własny `STATUS.md` oraz ADR `docs/adr/<numer-od-lidera>-kafel-bialystok-piaski.md`.
- Poza Gitem: dostarcz `Data/raw/derived/bialystok-piaski/`, a po opcjonalnym imporcie `game/Assets/_Generated/World/bialystok-piaski/`. Dowody w `artifacts/bialystok-piaski/` obejmują sumy SHA, polecenia, czasy i rozmiary, logi testów i raporty szwów. Wspólne katalogi, build_regions, route_links i tile_graph integruje lider.
- Odbiór offline: zgodne bbox i SHA, raster 8192², pełna heightmapa 2049², 64 chunki na tier, skuteczny eksport trasy, brak kolizji na trasie, cztery testy budżetowe zielone, wyniki GIS i szwów z listą wyjątków bazowych. Wynik kontekstowy wymaga zatwierdzenia przez lidera. Odbiór po imporcie: dowód Win64 i przejazd na dostępnych szwach, zgodnie z receptą.
