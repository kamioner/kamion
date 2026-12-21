# Q6-18 — TAK w izolowanym lab Win64

Gałąź codex-ktl-q6-18-s25, baza cfa4b22bf0. Unity 6000.3.28f1, GTX 1070, D3D11, High 1280×720. [Clear](clear.png) i [overcast](overcast.png) obejrzane. Lewa kolumna przed, prawa po. U góry detail-3 z ciągłym prawym poboczem, u dołu 080-080-road bez klina gruntu, z zachowanym żwirem. Obie usterki widoczne też w [bazie Q5-20](base.png). W original i final pełne PNG, player.log i cameras.txt. Pozycje kamer stałe w obu przebiegach. Szew w lokalnym układzie pary kafli, wieś według road.txt Q5-20. Szare tło poza kaflem wynika z izolacji.

## Pomiary

- Oryginalny ProfiledSeamSupportsBothShoulders 68/68 → 68/68. Nowy LoadedWheelCrossesBothShoulders, wcześniej brak. Osobne koło WheelCollider na obciążonym Rigidbody, wymuszona prędkość pozioma 2 m/s, krok 5 ms, 250 kg, WORKING_VALUE. Dwa pobocza w obu kierunkach, 200 + 201 + 201 + 200 kroków, 802/802 z dodatnią siłą, oba MeshCollider drogi w każdym przejeździe, NMT wyłączony w tym teście. [PlayMode 2/2](PlayMode.xml). Kafle 092-090 i 091 mają identyczne SHA-256 w wersji testowanej i final. Bez próby ciężarówką.
- [Próbki trójkątów](final.txt) w otoczeniu szwu, prześwit względem zaokrąglonego NMT w cm. Pobocze minimum −3,7 → +0,8 i 1548 → 0 próbek niedodatnich na 11880. Asfalt −1,6 → +2,8 i 9 → 0 na 10824. Dla 080-080 generator łączy segmenty przekrojem na dwusiecznej. Po połączeniu minimum +4,6 cm asfalt, +6,5 cm żwir. Pomiar próbkowany z powtórzeniami, nie obejmuje starej dziury bez trójkątów. Wstępny profil wsi gubił widoczny żwir, w końcowym ograniczono spadek do 4 cm na 75 cm WORKING_VALUE. Widok od spodu i kontakt poza pasem drogi UNVERIFIED.
- [GIS 90/90](gis.txt) obejmuje test_budget_0221, test_typology_0238, test_world_v31, test_hero_bridge, test_ktl_export, test_ktl_gaps, test_ktl_seam_q405. Bez pełnej reszty GIS. Bajty 092-090 1715466 → 1716506, 092-091 1546431 → 1547298, 080-080 671742 → 721382.
- Import dw678-11 i knyszyn-w, BakeTrees, build i oba końcowe playery kod 0. Pierwsze czarne zrzuty z ukrytego okna odrzucono, podobnie próbę z brakującym 090. Sloty heavy zwolnione. Przywrócono śledzone skutki Unity. Pozostawiono 26 nieśledzonych .meta.

## Odtworzenie i integracja

Zmieniono tools/worldgen/ktl/review_shoulders.py, KtlFactoryPlayTests.cs, STATUS.md oraz lab.ps1 i lab.patch. W czystym worktree tej gałęzi z dostępnymi danymi importu, skopiować original z dowodów do katalogu zadania przed renderem. Generator wymaga nowego katalogu final.

~~~powershell
$d='artifacts/codex-ktl-q6-18-s25'
uv run --project tools/worldgen --with lz4 python -m tools.worldgen.ktl.review_shoulders ../../../artifacts/codex-ktl-q5-17-s25/combined/tiles F:/kamion-archiwum/ktl-podlasie "$d/final"
git apply "$d/lab.patch"
pwsh "$d/lab.ps1"
git apply -R "$d/lab.patch"
~~~

Łatka służy wyłącznie do odtworzenia kamer lab i sprawdzenia UV jak w Q5-20 na bazie bez jego integracji. Nie nakładać ponownie na zintegrowane Q5-20. Lider powinien włączyć trzy wpisy final/manifest.json i pliki .ktl do prywatnej migawki po Q5-17, sprawdzić zgodność pozostałych sekcji z równoległymi zmianami Q6 i powtórzyć odbiór całej trasy Q5-20. Nie zastępować pełnego manifestu wycinkiem. Bez zmian archiwum, zwykłego playera, scalania i push.
