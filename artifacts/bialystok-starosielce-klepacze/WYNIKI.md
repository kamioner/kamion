# Starosielce / Klepacze — kafel 21, fala 3

**Wygenerowany offline, odbiór warunkowy.** Gałąź tile-bialystok-starosielce-klepacze-s25. Bez importu Unity. Nie scalać jako gotowego przejazdu przed integracją i kontrolą szwu N.

## Pliki i odtworzenie

W Data/Regions/bialystok-starosielce-klepacze są region.yaml, terrain.json, ortho.json, roads.graph.json, buildings.geojson, build_manifest.json, sources.authored.json, route_endpoints.json, route_start.json, turn_restrictions.json, junction_checks.authored.json i overrides.yaml. Decyzję opisuje ADR 0381. Nie zmieniano wspólnych manifestów.

Worktree jest na C:, a stage-tile.ps1 dopuszcza tam tylko -CheckOnly. Trzy junctiony kierują do main. Nie zmieniałem ich. Użyłem istniejącego indeksu offline i przypiętych plików bez ponownego pobierania. Ze względu na zakaz zapisu do katalogów projektu produkty przekazuję w obrębie tego worktree. Ścieżki poniżej są względem katalogu raportu.

- generated/ zawiera 10 plików do umieszczenia przez lidera w Data/Regions/bialystok-starosielce-klepacze/generated/ w projekcie integracyjnym.
- scratch/run/Data/raw/derived/bialystok-starosielce-klepacze/ zawiera 248 plików, 871 035 927 B, poza Git. Zachować przed usunięciem worktree. KRTG jest w scratch/run/game/Assets/_Project/UI/Resources/CabDisplay/Nav/. Nie ma KNAV.
- check.txt, links.txt i inputs.sha256 dokumentują 16 wejść, 647 212 112 B. Logi poleceń, kody i czasy w times.txt. Końcowe przebiegi to ostatnie wpisy każdej operacji. Skrypty Python uruchamiać przez wskazany wgpy.cmd -B z katalogu worktree, KAMION_OFFLINE=1. Kolejność to osm_check.py, offline.py --region bialystok-starosielce-klepacze --offline-index, stage.py, test_inputs.py, pwsh artifacts/bialystok-starosielce-klepacze/rebuild.ps1, verify.py. Rebuild zajmuje i zwalnia heavy. W kopii testowej dołączono też art-source/truck/dims.json. Scratch nie jest odrębnym repo Git.

## Pomiary

| Wskaźnik | Przed | Po |
|---|---:|---:|
| Graf i budynki | tylko pin | 166 węzłów, 169 krawędzi, 15,27 km, 767 budynków |
| Braki NMT w pasie drogowym | 12 | 0 |
| Chunks High / Low | brak | 64 / 64 |
| GLB High w B, pierwszy i końcowy build | 533 941 372 | 533 349 224 |
| GLB Low w B | 226 480 232 | 225 500 936 |
| build_world w s | 968,56 | 913,44 |
| Cztery bramki budżetowe | 77/77 | 77/77 |
| GIS zaliczone / błędy | 5002 / 27 | 5004 / 25 |

Bbox zgodny z ADR. Teren 121,93–150,58 m. NMT 2025 uzupełnia 694 węzły pola i 25 marginesu. IDW uzupełnia jeden punkt poza drogą (772713,589855). Heightmapa 2049² i ortofoto GUGiK 8192² po 0,25 m bez braków. verify.py sprawdza SHA manifestu regionu, ortofoto, R16 i 128 GLB. Maksima dziewięciu estymacji city_outer wynoszą 1 415 351 / 420 546 trójkątów High / Low wobec 2 400 000 / 1 050 000 z test_city_budget_s25.py. Zero przekroczeń. Pomiar FPS oczekuje.

## Przejazd i szwy

PBF 08.11.2026 © OpenStreetMap contributors ODbL. Wodociągowa → Kolejowa, way 196782691, 1236410012, 1442577507, 322857121. Check-route przeszedł 25 węzłów. Eksport 680 punktów na 1360 m. Ominięto Niewodnicką z maxweight=15 i hgv=designated. Zakazy 19720706 i 19720707 nie dotyczą tego przebiegu. Minimalny promień okręgu przez trzy punkty toru to 13,59 m przy odstępie dwóch próbek i 18,76 m przy trzech w pobliżu (772589,44; 590253,73). Wynik zależy od próbkowania. Wjazd na działkę, obwiednia naczepy, rzeczywiste oznakowanie i aktualna legalność UNVERIFIED. Brak niezależnego nowszego potwierdzenia terenowego.

- route_obstacles.json wykazuje 0 kolizji, 0 wizualnych przeszkód i 0 braków powierzchni. edges.log wykazuje 0 podejrzanych par. Brak ścian terenu powyżej 0,15 m.
- generated/road_consistency_qa.json zawiera 10 ostrzeżeń. Po eksporcie w pasie 30 m znalazły się krawężnik i zakończenie pasa przy n13959909096, dwa zakończenia przy n708115137 i jedno przy n5998136280. Pierwszy build nie miał jeszcze wyeksportowanej trasy przy tej kontroli. Sprawdzić te miejsca w playerze.
- E z dw669-paderewskiego ma 14 dróg, 0 FAIL, 4 przejścia i 3 UWAGA dla Z poza trasą (w37745825 +0,29 m, w217592903 i w350284856 +0,12 m). Kolejowa na (772875;589968,54) ma zgodną szerokość 6,5 m, różnicę osi 0 m i Z −0,03 m. Niewodnicka przecina E na N 590550,55 i S na E 771772,40.
- N przy (772177,438;591103) czeka na graf bialystok-starosielce-zachod. W tej rewizji jest tylko pin. Na W stwierdzono 9 way track, w tym 3 motor_vehicle=no, oraz 1 path. Nie wyznaczono połączeń ciężarowych W ani S.
- Obejrzano inspection.png z pięcioma porównaniami ortofoto 2024 i GLB oraz czterema mapami QA. Kierunki ramion głównego skrzyżowania są zgodne. Obrys utwardzenia i boczne dojazdy przy wschodnim wlocie Kolejowej są uproszczone. Czarne obszary poza polem nie pokazują sąsiada. Dowody w junctions/ i maps/.

## Otwarte bramki

GIS końcowo 5004 zaliczone, 25 błędów, 167 pominiętych, 1 xfailed. Lista każdego przypadku w exceptions.txt i szczegóły w gis.log. Reguła dachów i test wymiarów pojazdu przeszły po poprawkach. Pięć niepowodzeń wiąże się z integracją nowego ID (pokrycie katalogu, dwie kontrole eksportera, start_clear i aktualność tile_graph). Pozostałe obejmują m.in. limity dk8-wasilkow-02, dw671-jezewo-02 i dw678-01, dane DK65, reguły innych regionów, test kolejności powiatów Starosielc Zachód, materiały, raport fidelity, znaki i oczekiwany słownik fallback bez margin_samples. Brakuje arkusza DK65-04 w prywatnej kopii. Nie potwierdzono wszystkich wyjątków na czystej bazie.

Lider powinien przenieść produkty do izolowanego buildu, dodać ID i etykietę „Białystok — Starosielce / Klepacze” do region_menu, odświeżyć region_catalog, build_regions, route_links i tile_graph, sprawdzić KRTG/KNAV oraz ponowić GIS. Następnie wykonać kontrolę szwu N, import ze slotem heavy po sprawdzeniu PHONE_RUN, Win64, VQA High clear/overcast i przejazdy N–E. Nie było sceny bazowej do VQA przed. W tym zadaniu nie wykonano Unity ani zapisu poza worktree.
