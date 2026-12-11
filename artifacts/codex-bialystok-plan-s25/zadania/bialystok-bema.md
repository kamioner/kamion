# bialystok-bema — nowy kafel Białegostoku

ADR: 0365

Nowy kafel nr 5 na mapie. Fala miejska 1. Połącz Hetmańską, Kopernika i Pogodną. Zweryfikuj dojazdy do hal i place manewrowe.

- Pole `(-1,-2)` na siatce 2048 m. EPSG:2180 bbox `[774923, 591103, 776971, 593151]`. Kotwica `[775947, 592127]`, Z z NMT w PL-EVRF2007-NH.
- Powiat podstawowy `2061`, dodatkowe brak. Przecięcie z PRG 4.194304 km². Generuj cały prostokąt, zachowując połączenia dróg poza granicą miasta.
- Główne osie z przypiętego PBF: Mikołaja Kopernika, Składowa, Hetmańska, Octowa, Księdza Jerzego Popiełuszki, Pogodna, Bohaterów Monte Cassino. Dodatkowe waye klas drogowych w całym polu: 771 (najdłuższe: Generała Józefa Bema, Absolwentów, way 215556358, Celownicza, Handlowa).
- Kandydaci OSM **UNVERIFIED** do przejazdu i fikcyjnego zlecenia: way 228404366 (~616248 m² w polu, punkt 775459/591620), way 1192582191 (~50155 m² w polu, punkt 776277/592803), way 1167321217 (~44183 m² w polu, punkt 775935/592436). Wjazd ciężarówki, promień skrętu i ograniczenia udokumentuj po porównaniu grafu, aktualnych otwartych danych i ortofoto. Marka w grze jest fikcyjna.

## Punkty szwu do kontroli

Współrzędne E/N mierzone na OSM przed budową. Way ID i punkty pomogą wybrać węzły kontrolne oraz porównać obie jezdnie. Założenie o przejeździe pozostaje UNVERIFIED do czasu odbioru.

| Bok / linia [m] | Sąsiad | Przecięcia głównych osi (E, N) |
|---|---|---|
| N / 593151 | bialystok-antoniuk | Hetmańska [266053349] (775452.94, 593151.00), Hetmańska [266053344] (775463.83, 593151.00), Bohaterów Monte Cassino [1220298765] (776598.76, 593151.00), Bohaterów Monte Cassino [234021284] (776613.73, 593151.00), Kardynała Stefana Wyszyńskiego [1388818682] (776761.59, 593151.00) |
| E / 776971 | bialystok-piaski | Pogodna [55805648] (776971.00, 591498.90), Mikołaja Kopernika [249649182] (776971.00, 592255.31), Mikołaja Kopernika [1447105901] (776971.00, 592270.41), Kardynała Stefana Wyszyńskiego [1388818683] (776971.00, 592940.48) |
| S / 591103 | dw669-wiadukt | Transportowa [182849940] (776238.82, 591103.00), Transportowa [182849941] (776256.42, 591103.00), tertiary_link [779078909] (776275.02, 591103.00), Stefana Żeromskiego [665678895] (776279.10, 591103.00), Stefana Żeromskiego [249695623] (776296.37, 591103.00) |
| W / 774923 | dw669-starosielce | Octowa [355151587] (774923.00, 591426.52), Hetmańska [234926679] (774923.00, 591848.89), Hetmańska [26360548] (774923.00, 591868.04), Księdza Jerzego Popiełuszki [263565368] (774923.00, 592302.48), Księdza Jerzego Popiełuszki [263565369] (774923.00, 592327.11), Marczukowska [822802138] (774923.00, 593033.94) |

## Wykonanie

1. Ustaw `$rid = 'bialystok-bema'`. Pracuj w osobnym worktree od bazy przekazanej przez lidera. Przeczytaj `CLAUDE.md`, `docs/owner/AGENT-RULES.md`, `docs/06*` i [PRZEPIS.md](../PRZEPIS.md). Lider zapewnia rejestr oraz prywatny staging i przydziela numer ADR. Wspólne manifesty źródeł i pliki konfiguracji są po stronie lidera.
2. Wykonaj ingest z manifestem → build_region. Jeżeli lider dostarczy zaakceptowany indeks, wybierz offline-index z jego planem. Zapisz pin NMT, `route_endpoints.json` i punkty QA. Wybierz przebieg od szwu po legalnym i przejezdnym ciągu z priorytetu powyżej, potem uruchom `--check-route`.
3. Uruchom `build_world --context --refresh-restrictions` i `export-route` z recepty pod slotem heavy. Uruchom zestaw pomiarów GIS i cztery testy budżetowe. Kolejne testy GIS oraz szwy z dostępnymi sąsiadami są bramką przekazania. Obejrzyj zestawienia ortofoto z geometrią. Gdy zabraknie legalnego połączenia dla trasy kontrolnej, użyj procedury kafla kontekstowego z recepty i oddaj konkretny log błędu do lidera.
4. W opcjonalnym imporcie Win64 weź slot heavy, sprawdź PHONE_RUN, wykonaj VQA High clear/overcast przed i po tam, gdzie istnieje scena bazowa, i obejrzyj PNG. Gdy oddajesz wynik offline, oznacz import i VQA Unity jako oczekujące na odbiór lidera. Polecenia wykonuj na pierwszym planie. WIP i wpis STATUS.md z następną komendą po każdym etapie.

## Pliki i kryterium odbioru

- `Data/regions/bialystok-bema/` (użyj pisowni śledzonej przez Git), w tym `region.yaml`, graf, teren, budynki, ortho, manifest, trasa, restrictions, authored overrides i `generated/` tego kafla.
- Zatwierdź dozwolone manifesty per kafel: `Data/SourceManifests/*bialystok-bema*.json`. Opcjonalne KNAV/KRTG i ich .meta wyłącznie dla tego ID w `game/Assets/_Project/UI/Resources/CabDisplay/Nav/`. Zmień wyłącznie własny `STATUS.md` oraz ADR `docs/adr/<numer-od-lidera>-kafel-bialystok-bema.md`.
- Poza Gitem: dostarcz `Data/raw/derived/bialystok-bema/`, a po opcjonalnym imporcie `game/Assets/_Generated/World/bialystok-bema/`. Dowody w `artifacts/bialystok-bema/` obejmują sumy SHA, polecenia, czasy i rozmiary, logi testów i raporty szwów. Wspólne katalogi, build_regions, route_links i tile_graph integruje lider.
- Odbiór offline: zgodne bbox i SHA, raster 8192², pełna heightmapa 2049², 64 chunki na tier, skuteczny eksport trasy, brak kolizji na trasie, cztery testy budżetowe zielone, wyniki GIS i szwów z listą wyjątków bazowych. Wynik kontekstowy wymaga zatwierdzenia przez lidera. Odbiór po imporcie: dowód Win64 i przejazd na dostępnych szwach, zgodnie z receptą.
