# Białystok 25/25 · audyt integracji 3

**Wstrzymać aktywację wszystkich 25.** Stan 13.12.2026, 10:29 CET, baza 5abc58a41. Plan PRG obejmuje 16 aktywnych pól i 25 kandydatów (22 miejskie i 3 DW676). Każdy kandydat ma graf i trasę startową. Żaden nie ma wspólnego katalogu derived ani aktywnego łącznika na swoim kaflu. W opublikowanych odbiorach 0 PASS, 10 DO POPRAWY, 15 bez werdyktu.

## Zmiana od integ2

|Pomiar|[integ2](../codex-bialystok-integ2-s25/WYNIKI.md)|integ3|
|---|---:|---:|
|Grafy miejskie z trasą / 32|27|32|
|Miejskie world_manifest / 32|21|22|
|Grafy PRG / 41|36|41|
|Szwy PRG, w tym styki kandydatów|52 (35/49)|66 (49/49)|
|Przecięcia dróg / wiersze przejść|597 / 196|806 / 275|
|FAIL / UWAGA|11 / 5|0 / 9|
|Pary CSV UNVERIFIED|49|49|

Wszystkie 16 aktywnych pól mają world_manifest i katalog derived/world. U kandydatów 15/25 ma world_manifest i roads_qa, 10/25 bez obu. W 25/25 obecne region.yaml, sources.authored.json, roads.graph.json, route_start.json (ID, dodatnia długość i co najmniej dwa punkty), route_endpoints.json, turn_restrictions.json, junction_checks.authored.json, buildings.geojson, build_manifest.json, terrain.json i ortho.json wraz ze wskazanymi manifestami źródeł NMT i orto. Kontrola obecności nie potwierdza wszystkich hashy.

## Stan kandydatów

Pominięto prefiks bialystok-. Braki O i K oznaczają odpowiednio overrides.yaml i control_cameras_place.authored.json. Są to różnice względem zestawu 13 plików, do oceny według potrzeb kafla. G podaje liczbę JSON w generated i fragmentów zadeklarowanych w world_manifest. Wspólne GLB, R16 i orto są nieobecne w każdym wierszu. P/U oznacza pary CSV i wiersze UWAGA, wspólne pary liczą się przy obu końcach. UNVERIFIED oznacza brak WYNIKI.md w głównym artifacts/odbior-<id>-s25 przy ostatnim wpisie started. Nie przesądza o stanie procesu. Werdykty według nagłówków, również częściowe.

|Kafel|Braki|G|P/U|Odbiór i przyczyna|
|---|---|---|---|---|
|antoniuk|O+K|10/64|4/2|UNVERIFIED|
|bacieczki-dobrzyniewo|K|0/0|2/1|[DO POPRAWY](../odbior-bialystok-bacieczki-dobrzyniewo-s25/WYNIKI.md) · Zapory S, N i W w izolacji, kamery S/N poza końcami trasy.|
|bacieczki-lence|O+K|0/0|1/0|[DO POPRAWY](../odbior-bialystok-bacieczki-lence-s25/WYNIKI.md) · Brak łącznika do w208195563, sprawdzić łuk 478–484 m i HGV.|
|bacieczki-polnoc|—|10/64|4/0|[DO POPRAWY](../odbior-bialystok-bacieczki-polnoc-s25/WYNIKI.md) · Raport przed generacją, brak VQA i jazdy. Zachodni graf już obecny.|
|bagnowka|—|10/64|4/0|UNVERIFIED|
|bagnowka-sowlany|O+K|0/0|3/0|[DO POPRAWY](../odbior-bialystok-bagnowka-sowlany-s25/WYNIKI.md) · Brak jazdy na 3 stykach, próbka bez podłoża 0,153 m za S.|
|bema|—|10/64|4/0|UNVERIFIED|
|dojlidy-gorne|—|0/0 (S)|4/0|UNVERIFIED|
|dojlidy-izabelin|O+K|0/0|3/0|UNVERIFIED|
|dojlidy-kolonia|K|10/64|4/0|UNVERIFIED|
|dojlidy-solniczki|K|0/0|1/0|UNVERIFIED|
|dojlidy-stoczni|—|0/0|2/0|[DO POPRAWY](../odbior-bialystok-dojlidy-stoczni-s25/WYNIKI.md) · Brak jazdy przez oba styki, zapora W i detale organizacji ruchu.|
|dojlidy-zabludowska|—|10/64|2/0|[DO POPRAWY](../odbior-bialystok-dojlidy-zabludowska-s25/WYNIKI.md) · E→N 4/818 bez podłoża poza granicą, sprawdzić z sąsiadami i poprawić otoczenie.|
|krywlany-olmonty|—|10/64|3/0|UNVERIFIED|
|piaski|—|0/0|4/1|UNVERIFIED|
|pieczurki|—|0/0|4/0|UNVERIFIED|
|pieczurki-grabowka|—|10/64|2/0|UNVERIFIED|
|sienkiewicza|O+K|10/64|4/0|UNVERIFIED|
|skorupy|—|10/64|3/0|[DO POPRAWY](../odbior-bialystok-skorupy-s25/WYNIKI.md) · Odbiór częściowy bez GLB, importu, VQA i kontroli HGV.|
|starosielce-klepacze|K|0/0|2/3|UNVERIFIED|
|starosielce-zachod|—|10/64|3/1|UNVERIFIED|
|zawady-zachod|—|10/64|3/0|[DO POPRAWY](../odbior-bialystok-zawady-zachod-s25/WYNIKI.md) · Brak jazdy przez 3 styki, zapory 204927487 i 99899724, koniec 0,481 m poza E.|
|dw676-suprasl-01|—|10/64|3/1|[DO POPRAWY](../odbior-dw676-suprasl-01-s25/WYNIKI.md) · Brak jazdy, w249686131 bez rozpoznanego podłoża przy Wygodzie, zakaz samodzielnego startu.|
|dw676-suprasl-02|—|10/64|3/1|UNVERIFIED|
|dw676-suprasl-03|—|10/64|2/0|[DO POPRAWY](../odbior-dw676-suprasl-03-s25/WYNIKI.md) · Brak jazdy, detal ronda i zapora N do kontroli z 04 poza planem.|

S oznacza osobną kopię w .claude/worktrees/tile-bialystok-dojlidy-gorne-s25/artifacts/bialystok-dojlidy-gorne/staging/Data. Jest 10 JSON w generated, orto, R16 zgodny z SHA-256 w terrain.json oraz 128 plików chunk_*.glb z wariantami low. Dla 64/64 pozycji manifestu potwierdzono ścieżkę i rozmiar. Zgodność powierzchni i kolizji UNVERIFIED.

## Jedna kolejka zleceń dla lidera

1. Zabezpieczyć staging Górnych przed usunięciem worktree. Zweryfikować pochodzenie, hashe i warianty low. Odebrać derived oraz generated jako jeden zestaw. Dla pozostałych 24 odzyskać zgodne produkty z ekip lub odtworzyć je w izolacji, najpierw dziewięć pozostałych z G 0/0. Przyjąć po porównaniu manifestów, rastrów i GLB. Sprawdzić potrzebę O/K z tabeli.
2. Odświeżyć CSV przez scripts/export-bialystok-seams.py. Pole missing_graphs błędnie wskazuje Górne przy Izabelinie, Kolonii, Solniczkach i Zabłudowskiej. Zachować 49 par UNVERIFIED. YAML oraz runtime route_links.json zawierają po 65 wpisów globalnie, po 0 z tile wśród kandydatów. CSV opisuje wspólne boki, bez wskazania kierunku jazdy.
3. Wyjaśnić dwa jednostronne odcinki Porosły–Starosielce Zachód w208193918 i DW676 01–02 w1225165150. Sprawdzić filtry i dostępność. Następnie zweryfikować NMT Knyszyńska–Dobrzyniewo w310632174 (+0,21 m) oraz Paderewskiego–Klepacze w37745825, w217592903 i w350284856 (−0,29, −0,12 i −0,12 m). Sprawdzić osie Maczka–Antoniuk w25899430 (0,101 i 0,144 m) oraz Mickiewicza–Piaski w331850724 (0,103 m). Powtórzyć pomiar po uzupełnieniu roads_qa. NMT nie mierzy powierzchni GLB.
4. Przygotować łączniki testowe na legalnych kierunkach HGV od aktywnych sąsiadów, potem między kandydatami. Sprawdzić na połączonych scenach wskazane w tabeli próbki podłoża, zapory, łuki i końce tras w obu dozwolonych kierunkach. Skontrolować streaming, kolizje zestawu i detale wizualne. Nie otwierać prywatnego wjazdu na Bacieczkach Północ.
5. Zebrać 15 brakujących werdyktów i ponowić 10 odbiorów z tabeli po usunięciu przyczyn. Wymagać dowodów przejazdu Win64 i High clear/overcast. Dopiero dla potwierdzonych tras zaktualizować YAML, runtime, graf, katalog, menu i zestaw buildu. Powtórzyć testy tras i budżetów.

## Dowody i granice

[Stan 25 kafli](stan.json) · [pomiar szwów](seams.md) · [skrypt](audit.py) · [budżety](budgets.log). Pomiar przez wgpy.cmd -m tools.worldgen.qa.seams --tiles z listą regions + candidates z Data/build_regions.bialystok-full.json, drugi przebieg profili, przejścia włączone. Surowe seams.json w katalogu dowodów lidera. Cztery zestawy GIS 0221, 0238, world_v31 i hero_bridge dały 77 PASS. Historyczny błąd mediany 0238 nie powtórzył się. Dawnych błędów DW678 z test_route_links_s23 nie weryfikowano tym zestawem.

Audyt tylko do odczytu. Bez Unity, generacji świata, własnej VQA, jazdy, zmian w danych, aktywacji i wykonywania napraw. Zmiany w Git obejmują STATUS.md oraz pliki audytu w artifacts/codex-bialystok-integ3-s25.
