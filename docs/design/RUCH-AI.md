# Ruch uliczny AI — projekt D103

Propozycja do przeglądu, stan gałęzi 1c6849a17. [D103](../11_DECYZJE_WLASCICIELA.md) otwiera najpierw kolumnę, ruszanie i kolejkę na scenach testowych. Kolejne etapy poniżej są planem. Bez importu świata, pieszych, zaparkowanych aut i włączania ruchu w grze do osobnej decyzji lidera.

## Co przejąć z fali 16

W tym drzewie są Gameplay/DrivingLabLayout.cs, Gameplay/DrivingLabBootstrap.cs, Editor/Setup/DrivingLabSceneBuilder.cs i Tests/PlayMode/DrivingLabSceneTests.cs pod game/Assets/_Project. Brak Gameplay/Traffic, TruckBayFit.cs i samych kart g16-kolumna/g16-kolejka. Ocena dotyczy [kontraktów backlogu](../owner/BACKLOG-S22.md), implementacja i nazwy API UNVERIFIED.

- g16-kolumna / B-334. Zachować FollowingController jako jedyne źródło sterowania odstępem. Test prostej bez gracza sprawdza kolejność, rozłączne obrysy i wznowienie przez ogon. Nie wykazuje zachowania po zmianie lidera na łuku ani przy różnej długości aut. Adapter ma podawać wolny dystans między obrysami wzdłuż pasa.
- g16-kolejka / B-335. Najpierw B-309 (TruckBayFit z zapasem, dokładne minimum przechodzi) i B-334. BayQueue rozstrzyga równoczesne żądania ostatniej zatoki, przegrany jedzie dalej, zwolnienie po wyjeździe. Sprawdzić anulowanie po utracie kafla i odtworzeniu zapisu. Nie powielać kolejki ani edytować FollowingController w obu zadaniach.
- Przed integracją porównać rzeczywiste podpisy i testy z tym kontraktem. Brak zależności blokuje adapter, nie uzasadnia drugiej implementacji. Nowe próby budować w pamięci na wzór DrivingLab, bez zapisu wspólnej sceny.

## Stan i krok symulacji

Właścicielem agentów jest sesja jazdy. Kafel udostępnia dane, pula przechowuje ciała i widoki. Agent ma trwałe ID, profil, stan generatora losowego, cel, kolejkę odcinków, klucz pasa, s w metrach od wjazdu, prędkość, przyspieszenie, obrys, zamiar i aktywne rezerwacje. Stany jazdy to podążanie, oczekiwanie, przejazd przez konflikt, zmiana pasa, obsługa zatoki i zatrzymanie awaryjne. Powód zatrzymania trafia do śladu testu.

| Profil | Dane i decyzje |
|---|---|
| Osobowy | Obrys pojedynczego nadwozia, wybór celu lokalnego, zmiana pasa przy zysku czasu |
| Dostawczy | Własna wysokość, masa i droga hamowania, dojazdy lokalne po sprawdzeniu dostępu |
| Ciężarowy | Wymiary zestawu, naciski, zakazy HGV i okna czasowe, tor tylnej osi naczepy |
| Autobus PKS | Fikcyjna linia regionalna, uporządkowane przystanki, postój po rezerwacji i bezpieczny powrót na pas |

Parametry SI z profilu pojazdu lub jawne WORKING_VALUE w danych prób. Każdy stały krok czyta wspólną migawkę obrysów, wyznacza liderów i wnioski, rozstrzyga konflikty, następnie stosuje sterowanie i zapisuje wynik. Stabilne ID rozstrzyga remis po regułach i czasie oczekiwania. Kolejność obiektów Unity nie wpływa na wybór. Pauza zatrzymuje zegar i popyt. Bliskie pojazdy sterowane siłami i skrętem w fizyce, render interpolowany. Daleko poza strefą kontaktu integrować tylko s i prędkość. Przed możliwym kontaktem odtworzyć ciało z prędkością i orientacją, przy braku miejsca wstrzymać dopływ. Bez przesuwania Transform w Update.

## Wspólny graf i organizacja ruchu

[RouteGraph](../../game/Assets/_Project/Core/Navigation/RouteGraph.cs) z nawigacji pozostaje tylko do odczytu. Sceny tworzą ten sam typ w pamięci. Lokalny klucz to kafel, rewizja, directed = 2 × edge + dir, indeks pasa od lewej w kierunku jazdy. Czytać OutStart/OutDirected, zakazy no/only przez RestrVia, jednokierunkowość i dostęp dla profilu. Trasować do osiągalnego celu po dozwolonych wyjściach. Zmiana rewizji unieważnia trasę. Nie przenosić lokalnych indeksów między kaflami.

Próbkować Points po PointS, odwrócić odciętą i styczną dla dir=1. LaneCount i LaneMask uwzględniają kierunek. Wyznaczyć osie pasów z przekroju jezdni i wysokości nawierzchni sceny. Graf XZ sam nie określa szerokości, poziomu wiaduktu ani programu świateł. Przy zerowej liczbie pasów dopuścić pojedynczy tor tylko na potwierdzonym przekroju, bez wyprzedzania. Nieznaną geometrię wyłączyć z losowania. Dane prób generować, wyjątki wersjonować jako authored_overrides.

Łączniki między pasami wymagają zgodnego skrętu, miejsca na pełny obrys i potwierdzonego poziomu. Przed wjazdem rezerwować razem wszystkie przecinane strefy i wolny wyjazd. Zwolnić po przejściu ogona. Zajęty wyjazd oznacza oczekiwanie przed linią. Przy cyklu oczekiwania bez zajętych stref wybrać jeden wzajemnie ustępujący wlot po czasie i ID, nigdy wbrew sygnałowi lub zajętości.

- W scenie równorzędnej ustąpić z prawej, przy lewoskręcie także jadącemu prosto z przeciwka. W scenie oznakowanej zastosować priorytet wlotu i pełne zatrzymanie przy STOP. Nieznana organizacja blokuje wlot z diagnostyką.
- FlagRoundabout wskazuje geometrię. Na rondzie z ustąpieniem przy wjeździe sprawdzić lukę na obwiedni, pas i kolejny zjazd. Po minięciu zjazdu kontynuować do następnego dozwolonego, bez przecinania zajętego pasa.
- Faza dotyczy łącznika. Czerwone blokuje nowy wjazd, żółte pozwala dokończyć przy braku możliwości bezpiecznego zatrzymania, zielone nadal wymaga wolnego wyjazdu. Awaria przełącza na jawny plan znaków, bez niego zamyka wlot.

## Gracz

Rzutować ciągnik i naczepę osobno na wszystkie zajęte pasy, uwzględnić cofanie i zamiatanie na zakręcie. Najbliższa przeszkoda, linia i limit profilu ograniczają żądanie FollowingController. Przy nagłym wcięciu hamować do granicy profilu. Kontakt rozstrzyga fizyka, zdarzenie zgłosić raz na parę do rozdzielenia, zablokować zajęty obszar i wznowić po kontroli luki. Bez teleportu lub usuwania auta w kontakcie.

Wyprzedzanie tylko sąsiednim dozwolonym pasem tego samego kierunku. Sprawdzić przewidywane odstępy z przodu i tyłu przez cały manewr, zakaz przy węźle i brak danych za szwem. Kierunkowskaz przed ruchem, rezerwacja obu pasów do zejścia ogona. Przy utracie luki wrócić tylko jeśli wolne, inaczej hamować w zajętym korytarzu. Powrót po minięciu całego zestawu przechodzi ten sam test. Klakson gracza wymusza ponowną ocenę zagrożenia bez zmiany pierwszeństwa. AI ostrzega przy bezpośrednim zagrożeniu, ponawia dopiero po ustaniu zdarzenia i okresie wyciszenia.

## Popyt i streaming

Poniższe intensywności w pojazdach na godzinę na czynny pas wlotowy są WORKING_VALUE do prób syntetycznych. Nie opisują pomiarów Podlasia.

| Otoczenie | Noc | Dzień poza szczytem | Szczyt rano i po południu | Skład |
|---|---:|---:|---:|---|
| Miasto | 30 | 180 | 360 | przewaga osobowych, dostawy, linie |
| Wieś | 5 | 40 | 80 | lokalne i PKS wg rozkładu |
| S8 | 90 | 300 | 480 | tranzyt, większy udział ciężarowych |

Scenariusz podaje fazę doby z zegara gry. Interpolować natężenie przy przejściu, akumulować λ × sekundy gry / 3600 osobno na wlot. Kursy rozkładowe odliczać od popytu. Losować profil z uprawnionych wag wlotu, cel i wariant z ziarna wlotu. Przy braku luki odrzucać próbę i liczyć odmowy, bez nadrabiania serią. Mierzyć też faktyczną gęstość jako liczbę pojazdów na kilometr czynnego pasa, bo zator zmienia ją przy tym samym dopływie.

FlagNodeBoundary to kandydat na portal. Sparować po stabilnym kluczu przejścia, poziomie, kierunku i zgodności pasów. Niejednoznaczność zamyka przejście. Gdy oba kafle gotowe, przenieść ID i nadmiar s atomowo w jednym kroku, zachować zajętość starego pasa do zejścia ogona. Przesunięcie początku świata zmienia tylko projekcję lokalną. Nie tworzyć drugiego auta na wewnętrznym szwie.

Na zewnętrznej granicy tworzyć i zwracać do puli tylko poza widokiem kamery i lusterek, poza zasięgiem hamowania i bez konfliktów. Brak sąsiada widoczny z kabiny oznacza blokadę dopływu i hamowanie przed końcem. Przy zapowiedzi unload zamknąć nowe wjazdy, odpiąć indeksy i anulować niepodjęte rezerwacje. Dla widocznych lub kontaktowych ciał zachować lokalny obrys i ostatni bezpieczny tor do zatrzymania, bez referencji do zwolnionego kafla. Po powrocie sprawdzić rewizję i lukę. Spóźnione zdarzenia starej generacji ignorować. AI nie przypina kafli.

## Budżety i pomiar

[PERFORMANCE_BUDGETS](../PERFORMANCE_BUDGETS.md), [pc-budgets.json](../../tools/pcperf/budgets/pc-budgets.json) i [ADR 0309](../adr/0309-spojne-budzety-pamieci-streamingu-pc.md). Wszystkie progi WORKING_VALUE. StreamingSettings.BudgetForTier(tier, true) liczy WORLD_MEMORY rezydentnych kafli wraz z przypiętym odrodzeniem. Low/Medium 850 MB, High/Ultra 2000 MB. Zachować allowOneOverBudget i rejestrować przekroczenia. Dane AI rezydentne w kaflu doliczać do jego estymaty, wspólne pule mierzyć oddzielnie. Historyczny zapas korytarza nie jest pulą dla AI.

| Klasa PC 1080p | Klatka p95/p99 ms | Private / dedicated GPU peak MB | Propozycja AI CPU p95 ms/klatkę | Pula AI MB | Aktywni maks. |
|---|---|---|---|---|---|
| min Low 30 FPS | 36 / 50 | 4096 / 1792 | 1 | 16 | 24 |
| zalecany High 60 FPS | 18,5 / 25 | 7168 / 5120 | 0,8 | 32 | 48 |

Ostatnie trzy kolumny są hipotezami tego projektu, brak przydziału CPU w źródle. Medium zacząć jak Low, Ultra jak High. Mierzyć sumę kroków AI w klatce, osobno koszt kontaktów przez porównanie A/B i szczyt pamięci puli z widokami. Bufory stałe, zero alokacji podczas jazdy. Przy presji ograniczyć dopływ, rozłożyć planowanie dalekich tras, zwrócić niewidocznych dalekich agentów do puli. Nie pomijać lokalnych kontaktów ani nie zmieniać polityki świata. Utrzymane przekroczenie blokuje odbiór.

Ten sam player, sprzęt, ziarno, trasa i kamera, AI wyłączone/włączone, zator i przejścia przez narożnik. Zebrać frames.csv, memory.csv, process.csv, liczniki AI i WORLD_MEMORY oraz pc-report.md z scripts/pc-metrics.ps1. Ocenić wszystkie checks klasy, także hitching, GC i geometrię. Osobno High clear/overcast przed i po, obejrzeć PNG z kabiny i lusterka pod kątem pojawiania się aut, kontaktu kół, powtórzeń sylwetek i lakierów. Fikcyjne modele, bez logo.

## Zapis sesji

Po zatwierdzeniu kroku zapisać wersjonowaną sekcję z zegarem, ziarnami, kolejnym ID, akumulatorami wlotów, fazami sygnalizacji, agentami, postępem linii i czasami oczekiwania. Dodać rewizje grafu, pozy i prędkości ciał względem kafla, zajęte pasy manewru, właścicieli zatok i stref. Bez uchwytów Unity. Po odtworzeniu gracza i gotowości grafu zamrozić dopływ, odtworzyć obrysy, odbudować indeksy i zweryfikować roszczenia według ID. Kontakt wznowić bez powtórzenia zdarzenia. Przy sprzeczności z graczem pominąć agenta i zwolnić roszczenia. Zmieniony graf odrzuca zależne trasy i agentów, starszy zapis bez sekcji startuje z pustą pulą. Błąd sekcji AI nie unieważnia zapisu ciężarówki. Test porównuje decyzje po wznowieniu z biegiem ciągłym, bez wymogu bitowej zgodności fizyki.

## Kolejność wdrożenia

Karty w artifacts/codex-ruch-ai-plan-s25/zadania/. Numery wyznaczają kolejność integracji. Każdy moduł ma własny plik i test PlayMode oraz odpowiadające .meta. Pod game/Assets/_Project użyć Gameplay/Traffic i Tests/PlayMode, wyjątek TrafficFixture tylko w Tests/PlayMode. Test każdej karty składa zależności lokalnie. Podpięcie do produkcyjnego bootstrapu, streamera i zapisu pozostaje osobną integracją lidera po odbiorze scen. Bez zmian asmdef.

| ID | Moduł | Wymaga | Próba odbiorowa |
|---|---|---|---|
| 01 | Sceny próbne (TrafficFixture) | — | Dwukrotnie utwórz i zamknij prostą. Identyczny graf i brak obiektów po zamknięciu. |
| 02 | Krok i tożsamość (TrafficTick) | 01 | Na prostej odwróć kolejność rejestracji przy tych samych ID. Ślad decyzji identyczny, pauza nie przesuwa s. |
| 03 | Profile i obrysy (TrafficProfiles) | 02 | Na łuku porównaj tor auta i zestawu. Ogon zestawu zajmuje wewnętrzny pas dłużej, brak wymiarów blokuje start. |
| 04 | Trasa po grafie (TrafficRoute) | 03 | Na rozwidleniu z no-truck osobowy wybiera skrót, ciężarowy objazd. Po zamknięciu objazdu brak trasy, bez jazdy pod prąd. |
| 05 | Pozycja na pasie (TrafficLane) | 04 | Na prostej w obu kierunkach agent pozostaje po swojej stronie. Bez przekroju i liczby pasów brak spawnu. |
| 06 | Dynamika bliska (TrafficBody) | 05 | Na łuku zmień częstotliwość renderu przy stałym kroku. Auto pozostaje w korytarzu i zatrzymuje się przed przeszkodą przy zadanym zapasie. |
| 07 | Adapter B-334 (TrafficColumn) | 06 + B-334 | Na prostej zatrzymaj i uruchom lidera bez gracza. Brak przecięć i zamiany kolejności, ogon rusza. Powtórz na łuku. |
| 08 | Adapter B-335 (TrafficBay) | 07 + B-309 + B-335 | Przy zatoce odrzuć za krótki obrys miejsca. Dwóch chętnych na dokładne minimum daje jednego właściciela, drugi jedzie dalej. Wyjazd zwalnia miejsce. |
| 09 | Linia regionalna (TrafficBus) | 08 | Na pętli PKS obsługuje wolny przystanek, przy zajętym jedzie dalej i rejestruje pominięcie. Powrót czeka na lukę. |
| 10 | Łączniki pasów (TrafficConnector) | 05 | Na węźle pas tylko w lewo nie prowadzi prosto. Przejazd górą nie tworzy konfliktu z dołem. |
| 11 | Rezerwacja przejazdu (TrafficConflict) | 07,10 | Zablokuj wyjazd na krzyżówce. Nikt nie zajmuje środka. Po odblokowaniu drugi kolizyjny wlot czeka do wyjścia ogona. |
| 12 | Pierwszeństwo (TrafficPriority) | 11 | Na krzyżówce sprawdź ustąpienie prawemu, potem zamień priorytet znakiem. STOP wymusza postój. Przy symetrii kolumna w końcu rusza. |
| 13 | Rondo (TrafficCircle) | 12 | Na rondzie z ustąpieniem pojazd na obwiedni przejeżdża pierwszy. Zablokowany zjazd nie powoduje cięcia pasa. |
| 14 | Światła (TrafficPhase) | 12 | Na węźle czerwone zatrzymuje, zielone z zatorem nie wpuszcza. Awaria bez znaków blokuje wlot, pojazd wewnątrz kończy przejazd. |
| 15 | Obrys gracza (TrafficPlayer) | 07,11 | Na zakręcie ciągnik opuszcza pas przed naczepą. AI czeka do zejścia naczepy i hamuje po jej cofnięciu. |
| 16 | Wyprzedzanie (TrafficPass) | 12,15 | Na dwupasowej S8 osobowy mija zestaw i wraca z odstępem. Zajęcie luki przed startem anuluje manewr, na drodze z przeciwka brak próby. |
| 17 | Kontakt fizyczny (TrafficContact) | 15 | Na prostej wymuś kontakt z naczepą przez kilka kroków. Jedno zdarzenie, bez teleportacji. Po rozdzieleniu i nowym kontakcie kolejne zdarzenie. |
| 18 | Klakson (TrafficHorn) | 17 | Przy zatoce długi klakson gracza nie odbiera rezerwacji. Jedno ciągłe zagrożenie daje najwyżej jedno ostrzeżenie, nowe po wyciszeniu ponownie działa. |
| 19 | Popyt (TrafficDemand) | 09 | Na pustych wlotach przez godzinę gry przy stałej fazie liczba prób odpowiada tabeli. Po blokadzie brak serii zaległych aut. |
| 20 | Pula i widoczność (TrafficPool) | 06,19 | Na prostej z lustrem odrzuć widoczny spawn. Przy pełnej puli licznik odmów rośnie, po zwrocie ciało nie dziedziczy prędkości. |
| 21 | Szew grafu (TrafficPortal) | 10,20 | Na parze kafli przejedź szew przy zmianie początku świata. Jedno ID, ciągłość s po odjęciu długości krawędzi. Dwa dopasowania zamykają portal. |
| 22 | Wyładowanie (TrafficRetire) | 08,17,21 | Wyładuj sąsiada podczas wjazdu do zatoki. Brak wiszącej rezerwacji i zniknięcia widocznego ciała. Stary callback nie usuwa nowej generacji. |
| 23 | Zapis i migracja (TrafficSnapshot) | 13,14,16,18,22 | Zapisz w trakcie zmiany pasa i postoju PKS. Porównaj ślad po wznowieniu. Zmień rewizję i wczytaj starszy zapis, bez duplikatów i utraty gracza. |
| 24 | Próba łączna (TrafficScenario) | 23 | Przejedź od zatoru przez rondo do zatoki za szwem. Po powtórce z tym samym ziarnem te same przydziały i brak martwych rezerwacji. |
| 25 | Koszt i odbiór (TrafficMetrics) | 24 | W playerze Windows porównaj pustą i obciążoną scenę narożnika z progami projektu. Załącz CSV, raport i ocenę par PNG. Przekroczenie lub brak pomiaru blokuje PASS. |
