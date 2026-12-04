# Integracja po #12 · partia 4

Gałąź `codex-post12-integ4-s25` startowała z `62e2d696d` z partii 3. Najpierw scalono `main` z rewizji `027bf9722`, potem 18 gałęzi w zadanej kolejności. B-265 wszedł z `main` przez wcześniejsze scalenie `28c1ee8c8`. Raporty autorów i HANDOVER potwierdzały wcześniejszy odbiór poszczególnych pozycji offline. W chwili rozpoczęcia żaden z 18 końcowych commitów gałęzi nie był przodkiem partii 3. [Partia 3](../codex-post12-integ3-s25/WYNIKI.md) · [Przegląd](../codex-review-held5-s25/WYNIKI.md) · [Kolejność z rodzicami commitów](historia.txt)

| Kolejność | Gałęzie |
|---|---|
| 1 | `main` |
| 2–19 | `codex-b254-s25`, `codex-b255-s25`, `codex-b256-s25`, `codex-b257-s25`, `codex-b258-s25`, `codex-b259-s25`, `codex-b260-s25`, `codex-b261-s25`, `codex-b262-s25`, `codex-b263-s25`, `codex-b264-s25`, `codex-b266-s25`, `codex-b267-s25`, `codex-b268-s25`, `codex-b269-s25`, `codex-b270-s25`, `codex-b271-s25`, `codex-b272-s25` |

## Rozstrzygnięcia i odbiór

| Obszar | Stan na złożonej gałęzi |
|---|---|
| `main` | Telemetria zachowuje QPC, walidację procesu i ciągłości zapisu, porównanie percentyli oraz scenę początkową i raport odcinków. Przy starcie okna w regionie próba używa tego samego zegara co znacznik początku. Podgląd Biebrzy zachowuje możliwość wskazania danych przez zmienną środowiskową i szuka zasobów we wspólnym katalogu repozytorium. Most zachowuje osłonę przyczółka i próbnik podstaw B-265. |
| B-254/255 | Kotwa JRG2 wskazuje główny obrys przy zachowaniu obu obrysów. Próbnik cokołów może wycofać asset na rzecz regułowej bryły i kolizji. Próby źródłowe pokazały w JRG2 odchylenie po zamianie obrysów **0,274 → 0 m**, w Radulach dla tej samej siatki gruntu zapas **−0,039 → +0,011 m** i **11 673 → 11 659 tris** LOD0. [B-254](../codex-b254-s25/WYNIKI.md) · [B-255](../codex-b255-s25/WYNIKI.md) |
| B-256/257/258 | RGB v2 i zgodny odczyt LA v1, buforowana suma BDOT i `tree_stand`, pełne okno do potwierdzenia luki oraz próg pola każdej odciętej części. Powtórzono audyt DK65-04/05 na rzeczywistym NMPT/NMT. W obu kaflach po scaleniu RGB jest identyczne z zapisem B-256. Maska opisuje BDOT z buforem 40 m i ma odpowiednio **22 004 i 110 726** pełnych komórek, po **0** częściowych/pustych. Na tych pilotach jest po **0** obrysów `tree_stand`. Nakładanie obrysu autorskiego potwierdza osobny test, a wykonanie produktu Dojlid przypada po #12. [Pomiar](audyt-wejsc.log) |
| B-259/260 | Migawka geometrii poprzedza plan rzędnych. Zastosowanie planu wysokości poprzedza zrzut lub odczyt normalnych i eksport. Manifest przechowuje SHA obu planów. Wspólna próba eksportu porównała wierzchołki i normalne z obu stron na wszystkich LOD i odrzuciła normalne z geometrii sprzed uzgodnienia. Osobne pomiary autorów na archiwalnym szwie Knyszyna pokazały **2,059 → 0,0000067 m** i **36,28° → 0°** przy wspólnych próbkach. [Próby szwów](szwy-razem.log) · [Geometria](knyszyn-geometria.png) · [Oświetlenie](knyszyn-oswietlenie.png) |
| B-261/262/263 | Utrzymano zgodność mokrych rzędnych wraz z częściowym pokryciem obrysów, rezerwowym buforem osi BDOT i filtrem OSM `intermittent=yes`. Wspólna próba dała **7 zgodnych mokrych węzłów** i identyczne rzędne na szwie. Odrębny generator brzegu nadal opiera się na obrysach. Na migawce Tykocina **11 007,12 m²** tafli wypada poza obrysem użytym przez klasyfikator brzegów, a **125,27 m²** obrysu brzegu poza taflą. W archiwalnym produkcie **2 227 z 4 566** centrów próbek szuwarów pokrywa taflę w obu wariantach. To pomiar obrysów i punktów, gotowy pas po odświeżeniu i ocena na kamerach są `UNVERIFIED`. [Pomiar](audyt-wejsc.log) |
| B-264 i B-265 | Zwrot kap, dylatacji i ramy pomostu jest spójny z kierunkiem przebiegu, stopy i skrzydła mają niezależne podstawy próbkowane na konformowanym terenie. `roads/network.py` zachowuje wybór zachodniej kapy przy remisie oraz reguły B-239/B-241/B-243 dla pierwotnego `oneway=-1`. Zestaw ukierunkowany sprawdził również połączone oznakowanie i KRTG po tych zmianach. [Konflikty](konflikty.txt) · [GIS ukierunkowany](gis-zmiany.log) |
| B-266/267/268/272 | Każdy liniowy fragment zachowuje własną geometrię płyt, a licznik torów deduplikuje części tego samego źródła. Dane OSM z nowego odczytu wiążą węzeł z osią. Migawki bez tej informacji preferują tor naziemny przy remisie rzutu i odrzucają węzeł, który leży bliżej osi bezkolizyjnej. Złożona próba obejmuje linię zawracającą, tor równoległy, styk punktowy i tor bezkolizyjny, również w odwrotnej kolejności. Blender odczytał osobny pilot trakcji B-268, **2 624 tris High / 936 Low** w 3 siatkach na wariant. Przejście B-272 z próby autora daje **0 → 1 680 tris**. [Blender](blender-trakcja.log) · [B-268](../codex-b268-s25/WYNIKI.md) · [B-272](../codex-b272-s25/WYNIKI.md) |
| B-269/270/271 | Udział świateł poprawiono w grupach okien oraz przy przejściu w daleki pierścień. D3D11 WARP w próbie B-269 dał maksymalny błąd **4,40 → 0,27 pp**. Model B-270 miał **0/80 416** zmian decyzji po przesunięciu układu współrzędnych. B-271 dostarcza audyt dojść do zebr w C i Dojlidach. Odbiór tych trzech pozycji nie wymaga regeneracji treści kafla z ich powodu. [B-269](../codex-b269-s25/WYNIKI.md) · [B-270](../codex-b270-s25/WYNIKI.md) · [B-271](../codex-b271-s25/WYNIKI.md) |

## Pomiary na złożonych źródłach

| Próba | Przed | Po |
|---|---:|---:|
| DK65-04, liczba i pole luk | 13 · 2 389,51 m² | 1 · 1 947,01 m² |
| DK65-05, liczba i pole luk | 40 · 41 857,13 m² | 10 · 40 254,36 m² |
| DK65-02, obrys wody płynącej | 67 156,00 m² | 66 400,07 m² |
| DK65-03, obrys wody płynącej | 52 426,31 m² | 53 137,12 m² |
| Tykocin, obrys wody płynącej | 148 472,75 m² | 155 257,10 m² |

Pomiar wody odczytał siedem migawek i porównał obrysy w granicach kafla bez maski drogowej. Rozmiar eksportu, obciążenie i wygląd w playerze pozostają `UNVERIFIED`. [Skrypt](audyt-wejsc.py) · [Wyniki](audyt-wejsc.log)

## Testy offline

| Próba | Partia 3 | Partia 4 |
|---|---:|---:|
| Cztery bramki budżetowe GIS | 77/77 | **77/77** |
| Parser PC i dystrybucja | 253/253 łącznie | **294/294** |
| PhysicsRunner .NET | 406/406 | **446/446** |
| NavRunner .NET | 209/209 | **219/219** |
| ControlsRunner / HUD / Recorder .NET | 26/26 · 20/20 · 13/13 | **26/26 · 20/20 · 13/13** |
| Audio Python | 119/119 | **130/130** |
| Walidatory Blender | 9/9 | **10/10** |
| Worldgen i doctor offline / GPU A/B | 43/43 · 22/22 | **43/43 · 22/22** |
| Pełny GIS | 4 346 zaliczonych, 15 znanych niepowodzeń | **4 422 zaliczone, te same 15 niepowodzeń, 0 nowych** |

Próby GIS ukierunkowane dały **210 zaliczeń i 1 znane niepowodzenie** w `test_rail_0217.py::test_stage_is_opt_in`. Dwie dodane próby wspólnych szwów wody i terenu zaliczono osobno. Zakres pełnego GIS jest taki sam jak w partii 3. Wyłącza `test_build_twice_same_hashes` i 11 przypadków `test_world_roads.py` zależnych od uruchomienia generatora. Pełny przebieg trwał **1 godz. 23 min 09 s** wobec 1 godz. 29 min 20 s w partii 3. Pozostałe wyniki to 6 pominiętych, 12 wyłączonych i 1 xfail. Wszystkie 15 identyfikatorów niepowodzeń pokrywa się z partią 3. Ślad obejmuje wciąż trzy przekroczenia na archiwalnych kaflach: Starosielce Low 1 588 805 / 1 550 000 tris, `dw671-jezewo-02` High 2 102 182 / 2 000 000 i `dw678-01` High 2 112 856 / 2 000 000. Testy połączeń nadal zgłaszają 0,12 m różnicy długości i 2,452 m różnicy rzędnych na szwie. Kod wyjścia pytest wynosi 1. Po teście przywrócono LF w metadanych iglaków JRG2 i potwierdzono identyczny OID z HEAD. [Pełny log GIS](gis.log) · [Porównanie po identyfikatorach](porownanie-gis.json) · [Bajty po przywróceniu](skutek-uboczny-gis.txt)

About, Loop, Settings, Spawn, PC Settings, streaming, LampCheck, ponowne wiązanie sterowania, monity i culling również przeszły. PhysicsRunner zgłosił znane ostrzeżenie `xUnit1031`. Pierwszy przebieg parsera ujawnił błąd we wczytywaniu `Player.log` przy łączeniu odczytu sceny i QPC. Powtórka przeszła w całości. Pierwsze uruchomienia audio zatrzymały się na zależnościach `soundfile` i CFFI. Uzupełniono je z lokalnego cache w katalogu dowodów, a testy ponowiono przez `wgpy.cmd`. [Bramki](gis-budzet.log) · [PC](pc-dist.log) · [Fizyka](physics-runner.log) · [Nawigacja](nav-runner.log) · [Audio](audio-po.log) · [Kody wyjścia](exit-codes.txt)

## Dowody wizualne

Obejrzano poniższy audyt CHM ze złożonej gałęzi i obrazy autorów. Archiwum Unity High pochodzi z przebiegu #12 redo sprzed zmiany wody. Pary z Blendera, plansze geometrii i model HLSL opisują odpowiednie próby offline.

![DK65-04/05. Luki okapu przed i po wspólnej zmianie CHM](chm-razem-przed-po.png)

![Archiwum Unity High, DK65-02/03, clear i overcast, przed B-262](woda-high-przed.png)

![Tykocin, obrysy przed/po na ortofotomapie](woda-tykocin.png)

![Dwa tory, przed/po, geometria syntetyczna B-267](kolej-dwa-tory.png)

| Kamera albo próba | Clear | Overcast |
|---|---|---|
| Cokół Radul, Blender LOD0 | [Przed/po](radule-clear.png) | [Przed/po](radule-overcast.png) |
| Boki pomostu, Blender | [Przed/po](most-clear.png) | [Przed/po](most-overcast.png) |
| Przejście w Osowcu, Blender | [Przed/po](osowiec-clear.png) | [Przed/po](osowiec-overcast.png) |

![Okna przed i po, próba HLSL WARP z B-269](okna-przed-po.png)

## Przekazanie do odbioru

- [Pełny wykaz zmienionych plików](zmienione-pliki.txt) obejmuje kod świata i importu, rendering i telemetrię, konfiguracje autorskie JRG2, Radul, CHM i Osowca, testy, ADR-y oraz dowody. [Kontrola ścieżek chronionych](chronione-sciezki.txt)
- W [kolejce](kafle.csv) jest **85 unikatowych kafli**, w tym **43 do odświeżenia**, **3 tylko do kontroli** i **39 warunkowych**. Zawiera też odziedziczone pozycje z przeglądu held5. Najpierw piloty C, Radule, DK65-04/05, Knyszyn-w/Knyszyn jako jedna partia, DK65-02/03 z Tykocinem oraz Osowiec. Bokiny i most nad Biebrzą mają własne próby. Wpływ na produkcyjne SHA oraz zasięg pozostałych różnic zależą od przypiętych źródeł fali po publikacji #12.
- **Do wykonania po publikacji #12** pozostają przebudowa i import, świeże PNG Unity High clear/overcast przed i po, weryfikacja konfiguracji D3D11 i pomiar rzeczywistego playera Win64. Gotowa jest [procedura po publikacji](ODBIOR.md) z kolejnością szwów, poleceniami i kryteriami. Na gałęzi wykonano wyłącznie weryfikację offline.

| Rejestr | Proponowany wiersz |
|---|---|
| BACKLOG-S21 | B-254–B-272 bez B-265 · scalono 18 gałęzi na `codex-post12-integ4-s25` · 77/77 budżetów, pełny GIS 4 422 zaliczone, 15 znanych niepowodzeń i 0 nowych · import i player Win64 po #12 według kolejki. |
| ODBIOR-12 | Partia 4 · odbiór offline zapisany · po publikacji #12 scalić gałąź, odświeżyć 43 wskazane kafle z uzgodnionymi planami i dołączyć kadry High clear/overcast oraz pomiar playera. |
