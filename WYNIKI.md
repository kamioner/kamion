# ADR 0546 · codex-ktl-q5-01-s25

Odbiór techniczny NMT w Unity 6000.3.28f1 EditMode Win64 High. Kod 0, 11/11 kontroli. Domyślna ścieżka scen zachowana. KTL wymaga opt-in w edytorze. KtlTerrain rejestruje fabrykę i skrót biblioteki z export_batch, rozpoznaje siatkę Podlasia i tworzy wspólny mesh dla renderera i fizyki. WorldStreamer sprawdza komponenty, aktywuje po Place i odrzuca wynik anulowanej fabryki. KtlAcceptance wywołuje etapy streamera przez refleksję z kontrolowanym sąsiadem startowym.

Prawdziwy podlaskie-055-095 z export_batch, 524022 B, 636669 B surowych sekcji. SHA256 zgodny z manifestem. Przed aktywacją 0 opublikowanych rootów KTL, po aktywacji 1 z 279010 wierzchołkami i 553922 trójkątami, po unload 0. Raycast w środku trafia. Sprawdzono anulowanie przed publikacją i w fabryce, zwolnienie mesh i materiału oraz odrzucenie pustej siatki collidera. Failed w ostatnim wpisie P1 to oczekiwana próba ujemna. 78 testów pytest PASS w czterech zestawach GIS i test_ktl2.

Ostatnia pojedyncza próba edytora dała 7,984 ms odczytu z walidacją i 350,771 ms publikacji w ProgressKtlLoads. Odczyt zmierzono osobno. Publikacja obejmuje ponowną walidację, dekodowanie NMT, teselację i collider na głównym wątku. To ryzyko przycięcia. Nie kwalifikować do jazdy bez przeniesienia pracy poza główny wątek i pomiarów playera.

Obejrzano PNG High clear i overcast. Bezpośredni root przed streamingiem i po Ready mają parami identyczne SHA256. Po korekcie ekspozycji widoczna płaskorzeźba terenu bez przesunięcia. Własna kamera i presety EnvironmentLighting w próbie batch, bez sceny GLB i bez visual-qa.ps1. Materiał diagnostyczny. Brak oceny docelowego wyglądu, budynków, dróg, punktów, kontaktu kół, przejazdu, PlayMode i buildu. Graf GRF1 w tym eksporcie ma tylko plan drogi. Sprawdzić parę sąsiadów z GLB i fizyką przed rozszerzeniem eksperymentu.

Dowody w artifacts/codex-ktl-odbior-unity-s25 oraz kopia w artifacts/codex-ktl-q5-01-s25. Unity wygenerowało 26 niezwiązanych .meta, pozostawiono je poza commitem. Powtórzenie z katalogu worktree w PowerShell po sprawdzeniu PHONE_RUN

~~~powershell
. ./scripts/env.ps1
$a = 'artifacts/codex-ktl-odbior-unity-s25'
$owner = 'codex-ktl-q5-01-s25'
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { throw 'slot' }
try {
    uv run --project tools/worldgen --with lz4 python tools/worldgen/ktl/export_batch.py --tiles podlaskie-055-095 --out $a
    if ($LASTEXITCODE) { throw 'export' }
    Invoke-UnityBatch -LogFile "$pwd/$a/unity.log" -BuildTarget Win64 -Arguments @('-executeMethod','Game.World.Import.KtlAcceptance.Run')
} finally { pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner }
~~~


# Q10-01 · codex-ktl-q10-01-s25

Kod dla 02–06 zamrożony na c4187a228c32eed212c5961b8f2ac7c7332dd55f. Baza audytu 384f102872, po Q9 f62c02ff14 (exit=0, odbiór NIE, gate.log) merge 46b37decf2. Wznowienie z c9dd7264a4, merge main a0e545c4df. Tylko lab. Wykaz plików w files.txt w artifacts/codex-ktl-q10-01-s25.

## Regresje

Offline NUnit z atrapami Unity i wycinkami metod produkcyjnych. red.txt ze stosami 9/40 → final.txt 40/40. Kontrole poprawnych danych i B-06c zielone również przed. Komenda pwsh tests/ktl/Q10FixOffline.ps1.

- B-01 Water ogranicza wiersze do 0..255. Asercja pola po przycięciu również przy 1024.04 i -1032 m.
- B-02 Forest sprawdza zbiór pozycji i unikalność po podłogowym wyznaczeniu początku obu osi.
- B-03 Cover porównuje brzegi rastra wokół -6, -1, 0, 6 po poprawie ilorazu i reszty.
- B-04 Q10FixAtlasGeneration sprawdza obie kolejności zwrotów i pusty cache generacji.
- B-05 katalog wymaga sha256, generator=2 i dodatnich całkowitych bytes. ProviderRejectsBeforeScheduling odrzuca znak plus, z i długości 63/65. BothHexCases przechodzi.
- B-06 ColliderLostAfterActivation sprawdza sąsiadów po Clear. NextTileOnlyWithinBudget sprawdza kontynuację i wyczerpanie budżetu. RetireInsideMoveNext chroni pojedyncze Dispose i nowy wniosek. Brak potwierdzonego wycieku.
- B-07 WithdrawBlockedWorker z sukcesem i wyjątkiem. Wcześniej timeout testu 5 s, teraz zwrot przed sygnałem. Bufory i czytniki zwalniane po pracy. Stary wynik nie trafia do publikacji.
- B-08 PublishTwice sprawdza pełne kanały i ponowne użycie z fallbackiem. Quad z samymi pozycjami nadal potrzebuje generowania UV. Nie przypisujemy utraty UV wszystkim poboczom.
- B-09 b09-red.txt → b09-green.txt, 10/10 par w git z unikalnymi GUID. Po imporcie powtórzyć scripts/cli-jobs/wgpy.cmd -m pytest -q tests/ktl/test_q10fix.py.
- Osobny commit Buildings bez zmian treści metody (split.txt). Roslyn offline przed i po, compile-before-split.txt i compile.txt, ostrzeżenia CS0649 w WorldAtmosphere. GIS przez wgpy.cmd budget_0221, typology_0238, world_v31, hero_bridge 77/77 oraz B-09 razem 78/78 (gis-final.txt). Dodatkowy test_ktl.py nie zebrany, brak lz4 (interop.txt).

## Odbiór

Bez nowych zasobów, sprawdzono docs/LICENSES.md. Istniejące dane KTL w skali świata w metrach, dotychczasowy katalog i provider labu, Mesh w runtime, bez zmian pakowania playera. Test atlasu korzysta z art-source/world/vegetation.

Rachunek różnicowy surowych kanałów dla N wierzchołków z pełnym Color32 przy jednej kopii CPU i GPU to 2 × 4N = 8N B. Normale 12N i UV 8N zastępują kanały generowane, odpada tymczasowe 8N B przy pełnych UV. Brak nowych tekstur i mipów. Dochodzą bytes w katalogu (4 B danych na wpis plus wyrównanie), referencje generacji, zadania oraz pozostające do zakończenia pracy bufory. Szczyt zależy od nakładania prac, pojemności i narzutu alokatora. Limit 4194304 B WORKING_VALUE i wspólne 4 ms na klatkę UNVERIFIED.

Q10-odbior ma uruchomić Q10Fix EditMode i PlayMode Q10FixJourney (wczytanie, aktywacja, wyjazd i powrót), sprawdzić po każdym wyładowaniu liveMeshes=0 i atlasDelta=0, zmierzyć CPU+GPU względem bazy oraz czas strumienia. To asercje, rzeczywiste liczniki UNVERIFIED. Sprawdzić import meta oraz PNG przed/po z kamer Q8 High clear i overcast przy tym samym FOV. Bez Unity, build_world i aktywacji na tej karcie.

## Q10-03 · codex-ktl-q10-03-s25

Wynik offline pozytywny. Odbiór wizualny, PhysX i budżety playera UNVERIFIED. Wyłącznie lab KTL.
Baza bd9d38dba043ab614df20a2fde71ecf3446c88ab, kod i testy d3484280a003734671092f681006769950e71ba2.
Karta 01 w artifacts miała exit=0 z 2026-12-22T04:04:13. Lokalne odwołanie gałęzi było usunięte. Merge 5a6e5cb164 jest w bazie, jego drugi rodzic 420d0223d0 to raport z rodzicem c4187a228c zgodnym z WYNIKI. Bez kolejnego merge.

### Zakres i dostawa

- Procedural/KtlSurfaces.cs (Roads) i ContactStrip.cs oraz Q10RoadCut, Q10RoadGrade, Q10RoadMaterial, Q10RoadPost. GRF1 → PlanRoads → PlanJunctions → Geometry.Publish. Kolejność zajmowania rzutu to asfalt, kliny węzłów i żwir. Kontakt bierze te same indeksy i pozycje przed wyczyszczeniem partii. SceneContact.Lips nadal używa Solid. Spadek ze wspólnej płaszczyzny lokalnego NMT dla starszych danych bez profili, z zachowaniem brzegu kafla. Promienie, wysokości i progi WORKING_VALUE.
- authored_overrides dla PTS1 13553312488508563772 w 092-089. Słupek na osi GRF1 294679733 przesunięty w buforze dekodera z (18269,51008) do (18317,51110) w jednostkach 4 cm, wysokość z NMT 12630 cm. Odległość od siatki jezdni i pobocza wzrosła z 0 do 0,7153 m. Kontrola pionowych iglic na detail-4 w Q10RoadProbe.py.
- Źródła z docs/LICENSES.md, Poly Haven CC0 1.0, art-source/world/cc0/_raw/{asphalt_04,gravel_floor_02}, kanały diff, rough, nor_gl 2k. Bez pobierania. Generator scripts/cli-jobs/wgpy.cmd tests/ktl/Q10RoadMaps.py. Asfalt ma 4,04 m wzdłuż drogi i jeden okres w poprzek pasa dla toru kół, żwir 2 m. Zmiany albedo i gładkości w śladach zależą od współrzędnej poprzecznej pasa. Skala zużycia WORKING_VALUE. UV interpolowane przy cięciu.
- Cztery mapy PNG z .meta i LFS w World/Runtime/Streaming/Resources/Q10Road*. Albedo z gładkością w alfa oraz normalne GL. Współdzielone Resources.LoadAsync w streamingu, Load dla ścieżki synchronicznej, URP Lit, własność materiałów i siatek po stronie KtlRoot. Sprawdzić import i dostępność wariantu _NORMALMAP + _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A w playerze.
- Testy tests/ktl/Q10RoadOffline.ps1, Q10RoadProbe.py i Tests/PlayMode/Q10RoadJourney.cs z .meta. Spis w files.txt.

### Pomiary offline

Dowody w C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-q10-03-s25. Wejście F:\kamion-archiwum\ktl-podlasie. Dziewięć kafli 080-080, 109-078, 090-108, 092-087..092.
- pwsh tests/ktl/Q10RoadOffline.ps1 i scripts/cli-jobs/wgpy.cmd tests/ktl/Q10RoadProbe.py. probe.txt i geometry.txt. Wycięte metody produkcyjne z atrapami typów Unity. 135 wywołań Geometry.Publish, zgodne indeksy kontaktu, pozycje, UV i czyszczenie list. Zestawienie czworokątów bazowych bez osobnych nakładek skrzyżowań z nową siatką obejmującą kliny, bez SceneContact.Lips. Trójkąty 343136 → 356684, wierzchołki renderera 686272 → 440502.
- Test SAT asfalt–żwir w XZ. Pary trójkątów z penetracją ponad 0,2 mm WORKING_VALUE 25591 → 0, dla 092-089 1614 → 0. Pozostałe nakładki zaokrągleń do 0,1505 mm. Bazowe quady odtworzone z tych samych rzędów profilu. Osobno rzutowanie pionowe po każdym ramieniu 414 węzłów stopnia co najmniej 3, oś i dwa tory, do sześciu odcinków profilu. 392940 próbek i 0 MISS. Pięć szwów 092-087..092, 60 par sond ±5 cm, 0 MISS, 0 ponad 2 cm, maksimum 1,4716 cm. Bez symulacji pojazdu.
- Roslyn Q10RoadCompile.ps1, compile.txt. TileLab player i editor oraz Game.Tests.PlayMode OK. CS0649 w kodzie wspólnym, CS2008 dla pustego filtra EditMode, brak testu EditMode tej karty. GIS przez scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_{budget_0221,typology_0238,world_v31,hero_bridge}.py (cztery rozwinięte ścieżki), gis.txt 77/77.
- Obejrzano bazowe PNG Q8 High clear i overcast, Q10RoadBefore.png, zbliżenie detail.png. Bez Unity, build_world i własnych zdjęć po zmianie zgodnie z kontraktem kart 01–06.

### Rachunek pamięci i odbiór

- WORKING_VALUE przy RGBA32 bez kompresji GPU z pełnymi mipami 2 × 4 × (349525 + 87381) = 3495248 B łącznie, bez mnożenia przez nawroty. isReadable=0, format importu, staging i czas rezydencji CPU UNVERIFIED. Dwa materiały na kafel zastępują dotychczasowe, bez nowych instancji słupków.
- Przykład 092-091. V renderera 202160 → 161510, F 101080 → 122454. Przy kopii CPU i GPU, pozycja 12, normalna 12, tangent 16, UV 8, indeks 4 B, różnica 96ΔV + 24ΔF = −3389424 B. Kontakt z 5 × 13699 do 161510 wierzchołków, 12ΔV + 12ΔF = +1372668 B na kopię danych, osobno tablice managed, Mesh i cook PhysX. Pominięcie dawnych nakładek zawyża przyrost.
- Tymczasowe maski 40 B na trójkąt w blokach po 2048, listy komórek 4 B na indeks plus pojemność i słowniki. Partie przed publikacją 20V + 12F B bez pojemności list. Łączna alokacja managed planowania w teście 092-091 wyniosła 22774952 B z bazą. Nie wyznacza szczytu różnicowego. Dodatkowe bufory, jednoczesne kafle i instancje do pomiaru w playerze. Limit 12582912 B i wspólne 4 ms publikacji na klatkę UNVERIFIED.
- Lider w Q10-odbior uruchamia PlayMode Q10RoadJourney z KTL_INPUT, sprawdza raycast MeshCollider wlotów, szwy, trzy wizyty 092-089 i liczniki po wyładowaniu. Asercje liveMeshes=0, liveMaterials=0, do czterech unikalnych map między wizytami. Faktyczne liczniki i brak wzrostu zasobów UNVERIFIED. Sprawdzić również cienkie trójkąty po cook, przebicia NMT, ślady i brak pasów. Powtórzyć w playerze Q8 photos/080-080-road, 109-078-margin, 090-108-seam, 092-092-seam, seams/detail-2..6 i edge-2 w High clear i overcast bez zmiany FOV ani kadru.

# Zapis kursu w Unity • codex-zapis-kursu-unity-s25

Baza po git merge main (fast-forward) 1493d85596. Kod po zmianach f02eb6c89e. Unity 6000.3.28f1 Win64.

## Wynik

F2. Pierwsze otwarcie dyspozycji tworzy domyślną firmę także bez wcześniejszego Store.Create. Oryginał v1 przechodzi do katalogu firmy jako deliveries.v1.original. Profil pojawia się w active.txt po przygotowaniu księgi. Pusty profil po migracji miał 0 oczekujących zamiast 132, saldo 0 PLN i pozwolił przyjąć kurs. Test syntetyczny z wypłatą zachował 17 PLN (5 + 12, WORKING_VALUE), porzucił jeden oczekujący wpis. Nie wybieramy firmy za gracza przy utracie wyboru istniejących profili.

F3. Bez checkpointu, jego kopii i znacznika naprawa odczytuje księgę ponownie pod dispatch.lock. Test z dwoma oczekującymi wpisami wykazał blokadę przy zajętym pliku, potem porzucenie obu bez zmiany salda. Przy znaczniku obowiązuje ostrożniejsza reguła pojedynczego osieroconego kursu.

## Pomiary i dowody

- PlayMode przed i po 74/74 dla Petla07Tests, NavTripTests, Wave16RampSettlementTests, DeliveryLedgerTests. Razem z Petla03Tests 76/76, 0 pominiętych. tests/playmode-20261222-191118.xml i panels.jpg. KAMION_D105_CAPTURE włącza eksport. Obie skórki mają nazwę kursu i polski format wypłaty. Przy rozliczeniu pierwszeństwo ma kwota z checkpointu.
- Pełny EditMode początkowo 3017 PASS, 7 błędów, 198 pominiętych. Końcowo 3026 PASS, 0 błędów, 197 pominiętych, 0 nierozstrzygniętych na 3223. tests/editmode-20261222-184706.xml, w tym LocalLegacyCopy. Pominiętych nie zaliczam do PASS. Poprawiono testy typu MiniJson, tekstu BDOT, zwalniania atlasu, synchronizacji bufora audio i nasycenia głębokości wody. TrailerAssetBuilder.BuildBatch odbudował lokalny prefab z komponentem cienia.
- GIS 77/77 w 86,27 s, gis.log. NavRunner CargoCatalogTests 1/1, nav.log.
- DrivingLab visual-qa High clear i overcast, po dwie kamery przed i po, łącznie 8 PNG. Obejrzano qa.jpg, panels.jpg i kadry playera. W wariancie przed przywrócono czasowo adapter, trzy pliki UI i Petla03Tests z bazy. Kamery kontrolne pokazują HUD i plac, panel odmowy sprawdzono oddzielnie.
- Player testowy Win64 DrivingLab, źródła próby probe.cs i build.cs w artefaktach. Kod próby włączony tylko na czas budowy, pominięto zmianę numeru wersji Android w BuildInfoWriter. Test bez plików w player/trace.txt, na kopii v1 w driving/trace.txt. hashes.txt zawiera kolejno SHA-256 kopii, archiwum po migracji i oryginału, wszystkie identyczne. Oryginał 4908 bajtów. Księgi gracza nie dołączono do raportu.
- Cztery procesy na kopii. Wymuszone zakończenie po Accept przed checkpointem, ponowne przyjęcie, wymuszone zakończenie po pierwszym checkpoincie, wznowienie i zapis poza trasą, następnie odtworzenie etapu Driving. ID 81b9448e-375b-4eb4-b24e-63afc3cd7878 i 24300 gr zachowane. DW669 Bacieczki → bialystok-antoniuk, offRoute=true, leg=0. Kontrolowane pozycje przez SetPose i kotwicę sceny, prawdziwy TileGraph, DeliveryResumeAdapter, TrailerPickup i DeliveryDockAdapter. Panel UI Toolkit wyrenderowany na obrazie kamery testowej. driving/reverse.png oraz driving/outside.png pokazują obie odmowy, saldo po próbach 0 PLN.
- UNVERIFIED pozostają ręczny przejazd w pełnym wydaniu z mapą, wybór kursu przez kliknięcie, streaming i fizyczne manewry na docelowym placu. Próba diagnostyczna wywołuje adaptery bezpośrednio.

## Izolacja

Naruszenie izolacji w pierwszych czterech przebiegach Unity. Pomimo osobnego KAMION_DATA_DIR i -testResults pakiet Performance Testing nadpisywał istniejący LocalLow/woogitsugames/Kamion/TestResults.xml. Poprzedniej zawartości nie odtworzono. Nie usuwano pliku. Dodano -perfTestResults w scripts/test.ps1. W kolejnych logach 184233, 184706 i 191118 wpisy Saving results wskazują wyłącznie artifacts. Używać scripts/test.ps1, przy bezpośrednim -runTests przekazywać oba parametry. Tryb uruchamiany ręcznie z GUI edytora UNVERIFIED. Dane gry skierowano do osobnego katalogu. Pliki .meta utworzone przez import pozostawiono nieśledzone.

## Zakres i werdykt dla lidera

Wykaz zmian w pliki.txt. Główne pliki to CompanyProfile, DeliveryLedger, DeliveryRecovery, NavStreamFollower, GameDataPath, DeliveryDockAdapter, DispatchBoard, DispatchLabels i DeliveryReceiptView. Z odbior3 do 86a4d7307b przeniesiono również zmiany bramy DW669, obsługi granic kafli i powiązane testy. Nie kopiowano niezależnych zmian ruchu z tamtego main. Bez zmian ProjectSettings, Packages, asmdef i HANDOVER. Bez pushu.

Nie scalać codex-petla-fix-01-s25. Z czterech plików dwa to raporty, masa 38500 kg jest już w katalogu dw669-palety, a test CargoCatalogTests.cs jest identyczny z wersją w odbior3 i został włączony. Stare założenie o braku akceptacji jest nieaktualne. Zachować obecne surveyAccepted, bramę, pomiar i cenę. Następny krok lidera to odbiór na pełnym buildzie z wydzielonym KAMION_DATA_DIR, sprawdzenie fizycznego zjazdu na Antoniuk i dojazdu do rampy po restarcie.
