# BACKLOG-S28 • Jeden kurs przez Podlasie

Punktem odbioru dla lidera w #12/#13 jest powrót z ładunkiem przez Białystok → Knyszyn → Tykocin → S8 → Białystok. W tej kolejce odtwarzamy drogę na grafie testowym. W biurze gracz przyjmuje ofertę, po drodze może zmienić cel GPS, zatankować i zamknąć grę. Po powrocie ma odnaleźć ten sam zestaw, dostarczyć towar i móc wyjaśnić każdą zmianę salda. Gotowość rzeczywistych regionów pozostaje UNVERIFIED.

## Podstawa i granice

- [Wizja](../01_WIZJA_I_ZAKRES.md) i [bramki 1–2, 5–9](../03_ETAPY_I_BRAMKI.md) łączą odczucie jazdy jednym zestawem z pełną dostawą. [Architektura](../10_ARCHITEKTURA_I_DLC.md) i [ADR 0288](../adr/0288-petla-s8-dw671-tykocin.md) uzasadniają próby na oddzielnych paczkach regionów. Układ testowy jest umowny.
- [Decyzje](../11_DECYZJE_WLASCICIELA.md) D102 obowiązują w każdej próbie gospodarczej. PLN, stała cena z danych, jedna firma na profil, dzień do północy symulacji, próg z danych równy trzem opłaconym dostawom. Bez dodatkowych opłat. D103 ogranicza [ruch](../design/RUCH-AI.md) do prób bez pieszych i zaparkowanych aut. Numery AI oznaczają karty tego projektu.
- D105 i [system UI](../design/UI-SYSTEM.md) oraz [skórki](../design/UI-SKORKI.md). Każdy nowy stan ekranu przechodzi przez wspólny ViewModel i dwa widoki. Sprawdź najpierw Dyspozytornię, potem List przewozowy z tym samym wejściem. Porównaj znaczenie pól i skutek akcji. Zachowaj kontrast, hierarchię i polską typografię z docs/06.
- P1 według `artifacts/codex-petla-maczka-s25/WYNIKI.md`. Ślady Maczki dla S8 i Tykocina to odpowiednio 120773 + 554 ms i 1336 + 469 ms ładowania i aktywacji, zapas Ready 27 i 352 m. Odtwarzaj je zegarem testowym. Przyczyna rozrzutu UNVERIFIED. To próbki do regresji, bez ustalania limitów dla innych PC.
- Baza `e6bb7997a`. NavStreamFollower zmienia ramę GPS, WorldStreamer zarządza rezydencją, SaveCohort porównuje nagłówki Drive, Tractor i Ledger. W ruchu są już m.in. TrafficBus, TrafficConflict i TrafficPlayer. Sprawdzamy współdziałanie w nowych sytuacjach. Zależność od ID oznacza potrzebny kontrakt, stan wdrożenia sprawdzić przed startem.

## Jak czytać zadania

Ścieżki względem `game/Assets/_Project/`. Wskazane pliki to miejsca integracji. Dla każdej pozycji dodaj odrębny test `Tests/EditMode/B<nr>Tests.cs` z makietą w pamięci, bez importu. Liczby w scenariuszach są wejściami testowymi. S/M/L to WORKING_VALUE odpowiednio dla lokalnej reguły, integracji komponentów i próby wielosystemowej. „Tak” zatrzymuje wdrożenie do odpowiedzi na wskazane pytanie. „Nie” dotyczy opisanego zakresu offline. Odbiór sprzętowy i wydanie ruchu w regionach pozostają osobne.

M oznacza [zakład paszowy w Mońkach](../../research/podlasie/monki/WYNIKI.md), w szczególności osobne punkty przyjęcia zboża i wydawania paszy. W oznacza [typologię wsi](../../research/podlasie/wies/README.md), w tym bazę maszyn, silos i wiatę. Firmy, umowy i lokalizacje makiet są fikcyjne. Research nie potwierdza konkretnego kontraktu ani przejezdności.


## Pętla i paczki regionów

| ID | Cel gracza | Pliki | Odbiór offline | Rozmiar | Zależności | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-901 | Zachować doładowany wspólny odcinek przy zmianie trasy na Maczce | `World/Runtime/Streaming/WorldStreamer.cs`, `World/Runtime/Streaming/RoutePrefetch.cs` | W czasie aktywacji Maczki zamień plan A–Maczka–S8 na A–Maczka–Tykocin. Dla obu śladów P1 policz jeden odczyt i jedną aktywację wspólnego kafla. Nowa trasa dziedziczy gotowość Maczki, zapora na odnodze pozostaje do jej własnego Ready. | L | B-801, P1 | Nie |
| B-902 | Nie zgubić drogi do klienta po wyłączeniu wskazówek | `Gameplay/NavStreamFollower.cs`, `World/Runtime/Streaming/BranchDemand.cs` | Wyłącz prowadzenie w połowie kursu. Usuń popyt GPS, zachowaj popyt fizyczny pod zestawem i ID odbiorcy. Ponowne prowadzenie zakłada tylko jedną rezerwację tego wylotu. | M | B-801 | Nie |
| B-903 | Wrócić z menu na tę samą drogę po zmianie wariantu paczki | `World/Runtime/Streaming/TileSceneSource.cs`, `World/Runtime/Streaming/StreamingContentChoice.cs` | Wczytaj Maczkę w High, w menu wybierz lżejszy wariant tego samego ID. Gdy katalog wskazuje inną rewizję, żądaj nowej dzierżawy. Sprawdź identyfikator użytej sceny i brak mieszania koliderów obu wersji. Brak wariantu zgłoś przed startem. | M | P1, ADR 0273 | Nie |
| B-904 | Przejechać przez granicę paczek z identycznymi lokalnymi numerami dróg | `World/Runtime/Streaming/RouteLinks.cs`, `World/Runtime/Streaming/RegionPageCache.cs` | Na ciągu miasto–wieś–miasteczko nadaj drogom ten sam indeks lokalny. Usuń środkową stronę z cache i wczytaj ponownie. W obu kierunkach porównaj pełne pary region i droga z wzorcem. | M | ADR 0288 | Nie |

## Kurs, firma i zapis

| ID | Cel gracza | Pliki | Odbiór offline | Rozmiar | Zależności | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-905 | Zatankować po drodze bez utraty postępu u klienta | `Gameplay/CustomerOffers.cs`, `Gameplay/DeliveryLedger.cs` | Po dwóch wypłatach wstaw paragon stacji z tym samym lokalnym numerem co trzecia dostawa. Paragon nie zmienia progu, wypłata otwiera ofertę, powtórzenie importu zachowuje saldo i dostęp. | M | D102 | Nie |
| B-906 | Zobaczyć rzeczywisty stan zbiornika i konta po przerwaniu zakupu | `Gameplay/FuelLedger.cs`, `Gameplay/RefuelVolume.cs`, `Gameplay/GameBootstrap.cs` | Przerwij między aktualizacją litrów i zapisem obciążenia. Po odzyskaniu porównaj parę litrów i PLN z poprzednią lub pełną transakcją. Ponowienie tego samego zakupu daje dokładnie jeden paragon. | L | D102, B-333 | Nie |
| B-907 | Chronić kurs przed uszkodzeniem zawartości zapisu | `Core/SaveCohort.cs`, `Gameplay/DeliveryRecovery.cs` | Zmień bajt zawartości Tractor przy komplecie poprawnych nagłówków. Wykryj rozbieżność z odciskiem przed zmianą żywej sesji. Po podstawieniu oryginału odtwórz zestaw, kurs i saldo razem. | M | B-514 | Nie |
| B-908 | Przyjąć kolejny kurs w tej samej sesji bez starej rampy | `Gameplay/DeliveryFlow.cs`, `Gameplay/UnloadGate.cs` | Po wypłacie w Białymstoku przyjmij kurs od tego samego klienta. Pozostań w strefie poprzedniej rampy. Zaległe wyjście i wejście nie zaliczają odbioru ani rozładunku nowego kursu. Właściwa rampa działa. | M | B-319, D102 | Nie |

## Ruch, sterowanie, dźwięk i interfejs

| ID | Cel gracza | Pliki | Odbiór offline | Rozmiar | Zależności | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-909 | Minąć autobus obsługujący dwa przystanki o tej samej nazwie | `Gameplay/Traffic/TrafficBus.cs`, `Gameplay/Traffic/TrafficRoute.cs` | Na trasie wieś–Knyszyn nadaj różnym zatokom tę samą nazwę. Zajmij pierwszą. Autobus pomija tylko jej ID i obsługuje drugą raz, również po zmianie początku świata. | M | D103, AI 05–09 | Nie |
| B-910 | Nie utknąć za autem skręcającym przy niedziałających światłach | `Gameplay/Traffic/TrafficPhase.cs`, `Gameplay/Traffic/TrafficConflict.cs` | Wyłącz sygnał po przyznaniu rezerwacji przed wjazdem. Cofnij niewykorzystane pozwolenie, zachowaj ochronę auta już wewnątrz. Po powrocie zielonego kolejka rusza bez podwójnego właściciela. | M | D103, AI 10–14 | Nie |
| B-911 | Zachować bieg przy sprzecznych sygnałach lewarka | `Input/HShifterMapper.cs`, `Input/HidWheelDriverInput.cs` | Podaj jednocześnie dwie bramki jazdy w przód w obu kolejnościach. Nie wysyłaj żądania ani sztucznego luzu. Po ustaleniu jednej bramki wyślij jej cel raz. Powtórz na wysokim zakresie. | M | ADR 0263 | Nie |
| B-912 | Usłyszeć zmianę kierunku siły w siodle przy zmianie obciążenia | `Vehicle/Physics/Components/FifthWheel.cs`, `Gameplay/TrailerRattleGate.cs` | Wymuś ciąg, wybieg i hamowanie z podpiętą naczepą. Wyzwól stuk po przejściu wzdłużnej składowej KingpinLoadLocal między przeciwnymi progami z danych testu. Drgania przy jednym progu i rozpięcie nie wyzwalają kolejnego. Nie zmieniaj sił solvera. | M | B-314, istniejący sygnał sprzęgu | Nie |
| B-913 | Usłyszeć odcięcie sprężarki mimo przycięcia obrazu | `Vehicle/Physics/Components/Pneumatics.cs`, `Gameplay/TruckAudioController.cs` | Odtwórz dwa cykle sprężarki, drugi w całości między odczytami audio. Porównaj z renderem po każdym kroku fizyki. Każde odcięcie daje jeden impuls audio, stałe ciśnienie i inicjalizacja z pełnym zbiornikiem dają ciszę. Użyj rejestratora zdarzeń. | M | istniejąca pneumatyka | Nie |
| B-914 | Widzieć na HUD bieg rzeczywisty podczas synchronizacji AMT | `UI/Skins/ScreenModels.cs`, `Gameplay/ShiftFeedback.cs` | W obu skórkach przeprowadź żądanie, synchronizację i odrzucenie. Pole biegu odpowiada stanowi przekładni w każdym kroku. Po udanej zmianie cel zostaje biegiem dopiero przy załączeniu. | S | D105, AMT | Nie |
| B-915 | Rozpoznać w obu skórkach niezatwierdzone tankowanie | `UI/Skins/Modules/M06/TruckModel.cs`, `UI/Skins/Modules/M06/TruckPanel.cs` | Podaj oczekującą operację, błąd zapisu i ponowne potwierdzenie. Do zatwierdzenia nie pokazuj kwitu ani nowego salda. Po sukcesie obie skórki wskazują ten sam numer i PLN. | M | B-906, D105 | Nie |

## Próba całego kursu

| ID | Cel gracza | Pliki | Odbiór offline | Rozmiar | Zależności | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-916 | Przejechać pełny kurs po pętli z wymuszoną awarią zapisu na stacji | `Gameplay/DrivingLabBootstrap.cs`, `Gameplay/DeliveryRecovery.cs` | Porównaj ciągłą jazdę Białystok–Knyszyn–Tykocin–S8–Białystok z restartem na stacji i ponowieniem płatności. Wymagaj tej samej kolejności portali, końcowych litrów, jednej wypłaty i identycznego salda. | L | B-901, B-906, B-907, B-908, B-905, B-915 | Nie |

## Podlasie, kariera i postoje

| ID | Cel gracza | Pliki | Odbiór offline | Rozmiar | Zależności | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-917 | Wybrać załadunek paszy spod silosu w Mońkach | `Gameplay/ManifestLoad.cs`, `Gameplay/DockEnvelope.cs` | Na makiecie M skieruj pustą naczepę do punktu wydawania paszy. Kosz przyjęcia zboża nie rozpoczyna załadunku. Przejazd pod właściwym wylotem bez postoju również nie zmienia masy. | M | M, B-317 | Tak, zatwierdzić typ naczepy do paszy luzem? |
| B-918 | Dowieźć zboże ze wsi do zakładu w Mońkach | `Gameplay/CargoFit.cs`, `Gameplay/UnloadGate.cs` | Dla zboża z gospodarstwa W sprawdź zgodność z punktem przyjęcia M. Odrzuć stanowisko wydania paszy i rozładunek z otwartym zleceniem innego gospodarstwa. Poprawny odbiór zamyka partię. | M | M, W, B-917 | Tak, włączyć przewozy zbóż luzem? |
| B-919 | Odebrać maszyny z bazy pod Białymstokiem parami | `Gameplay/MapOffers.cs`, `Gameplay/ManifestLoad.cs` | Na placu W z dwoma identycznymi wizualnie elementami użyj numerów partii. Dwukrotny skan pierwszej sztuki nie zamyka kompletu. Druga kończy odbiór w dowolnej kolejności. | M | W, B-316 | Tak, wprowadzić kompletację po sztukach? |
| B-920 | Wrócić z serwisu rolnego do tej samej wsi z naprawioną częścią | `Gameplay/CompanyDirectory.cs`, `Gameplay/CustomerOffers.cs` | Po dostawie części do fikcyjnej bazy W pod Białymstokiem odsłoń kurs zwrotny do gospodarstwa źródłowego. Druga wieś z tym samym klientem nie dostaje tej partii. | L | W, D102 | Tak, wprowadzić powiązane kursy serwisowe? |
| B-921 | Sprawdzić najdłuższą serię dni pracy firmy | `Gameplay/CompanyDaySeries.cs`, `Gameplay/CompanyProfile.cs` | Na dniach z wypłatą, samym zakupem, przerwą i dwiema kolejnymi wypłatami wskaż najdłuższy ciąg dni z wypłatą i jego daty. Dwa kwity jednego dnia liczą się raz. | S | D102 | Nie |
| B-922 | Porównać zarobek na godzinę jazdy u klientów | `Gameplay/TripNetSummary.cs`, `Gameplay/ReceiptCompanyHistory.cs` | Zsumuj wynik i czas jazdy osobno dla każdego klienta. Przy kursach różnej długości porównaj iloraz sum z ręcznym wzorcem. Pauza nie dodaje godzin, zerowy czas daje brak wyniku. | M | D102, B-705 | Nie |
| B-923 | Odnaleźć poprzednie kursy tą samą drogą po zmianie regionów | `Gameplay/DeliveryReceipt.cs`, `Gameplay/CompanyDirectory.cs` | Zapisz w historii kolejność regionów z powtórzeniami. Po usunięciu paczki zachowaj etykiety archiwalne. Filtr przez Tykocin odróżnia kurs powrotny przez S8 od odwrotnego. | M | D102, B-401 | Nie |
| B-924 | Zostawić miejsce na wysunięcie podpór na parkingu | `Gameplay/ParkingExit.cs`, `Gameplay/DockEnvelope.cs` | Na dwóch równych stanowiskach umieść odpływ pod jedną podporą. Dla odstawienia wskaż wyłącznie stabilne miejsce. Zwykły postój połączonego zestawu nadal dopuszcza oba. | M | B-309, dane podpór | Tak, dopuścić odstawianie naczepy poza firmą? |
| B-925 | Dokończyć tankowanie po przestawieniu zestawu do innego dystrybutora | `Gameplay/FuelStation.cs`, `Gameplay/FuelQuote.cs` | Przerwij przed zatwierdzeniem przy A i przejedź do B. Opóźniona zgoda A nie dolewa litrów. B wymaga nowej wyceny z danymi B i wystawia własny paragon. | M | B-906, D102 | Nie |

## Ruch regionalny

| ID | Cel gracza | Pliki | Odbiór offline | Rozmiar | Zależności | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-926 | Pozwolić AI ominąć nieczynny przystanek na zmienionej trasie | `Gameplay/Traffic/TrafficBus.cs`, `Gameplay/Traffic/TrafficConnector.cs` | Zmień dozwolone skręty przed zatoką. Autobus wybiera legalny łącznik zastępczy, zwalnia rezerwację i nie zalicza przystanku. Bez alternatywy zatrzymuje się przed węzłem. | L | AI 09–12 | Nie |
| B-927 | Wjechać na rondo po przejeździe długiego autobusu | `Gameplay/Traffic/TrafficCircle.cs`, `Gameplay/Traffic/TrafficBody.cs` | Zatrzymaj autobus z przodem za zjazdem i tyłem na obwiedni. Konfliktowy wlot czeka na tył, niezależny może ruszyć. Po zejściu ogona zwolnij tylko zajęte sektory. | M | AI 06, 09, 13 | Nie |
| B-928 | Przejechać z AI przez granicę dwóch gmin o innym natężeniu ruchu | `Gameplay/Traffic/TrafficProfiles.cs`, `Gameplay/Traffic/TrafficTick.cs` | Ustaw różne tabele popytu po stronach szwu. Zmień gminę w trakcie kroku i wróć. Porównaj liczbę prób z całką po czasie w każdej strefie, bez ponownego naliczania startu. | M | AI 19, 21 | Nie |
| B-929 | Zachować odstęp przy zmianie pasa przerwanej przez zjazd gracza | `Gameplay/Traffic/TrafficPlayer.cs`, `Gameplay/Traffic/TrafficLane.cs` | Na makiecie S8 zacznij powrót AI na prawy pas. Przetnij lukę naczepą już po rozpoczęciu powrotu. W każdym kroku sprawdź rozłączność obrysów i zwolnienie obu rezerwacji po zakończeniu. | L | AI 15–16 | Nie |

## Kierownica, fizyka i warunki jazdy

| ID | Cel gracza | Pliki | Odbiór offline | Rozmiar | Zależności | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-930 | Nie poczuć uderzenia kierownicy przy przesunięciu początku świata | `Input/ForceFeedback.cs`, `Vehicle/Physics/Components/Steering.cs` | Podaj identyczny ślad sił opon w dwóch próbach łuku, w jednej przesuń początek świata. Atrapa IForceFeedbackSink ma dostać tę samą serię momentów włącznie z krokiem przesunięcia. | S | ADR 0263 | Nie |
| B-931 | Zachować kontrolę po błędnej próbce pedału | `Input/WheelAxis.cs`, `Input/PcWheel.cs` | Pomiędzy prawidłowe próbki wstaw NaN i nieskończoność. Gaz nie rośnie, zły odczyt nie zeruje wciśniętego hamulca, wyjścia są skończone. Następna dobra próbka przywraca mapowanie. | S | ADR 0263 | Nie |
| B-932 | Uniknąć dwóch zmian biegu po jednym pociągnięciu łopatki | `Input/HidWheelDriverInput.cs`, `Vehicle/Physics/Components/AmtController.cs` | Przytrzymaj łopatkę podczas przejścia z ręcznego na automat i z powrotem. Zarejestruj jedną komendę. Zwolnienie i ponowne wciśnięcie daje drugą niezależnie od liczby kroków fizyki. | M | ADR 0263 | Nie |
| B-933 | Poczuć rozkołysanie kabiny po odpięciu obciążonej naczepy | `Vehicle/Physics/Components/CabSuspension.cs`, `Vehicle/Physics/Components/FifthWheel.cs` | Na postoju usuń nacisk z siodła. Porównaj ugięcie z pustym ciągnikiem, po ustaleniu wymagaj powrotu do jego równowagi w tolerancji testu solvera. Powtórne rozpięcie nie wzbudza kabiny. | M | B-317 | Nie |
| B-934 | Odróżnić hamowanie naczepy na suchym placu od mokrego ciągnika | `Vehicle/Physics/Components/TireModel.cs`, `Vehicle/Physics/TrailerModel.cs` | Przesuń granicę mokrej nawierzchni pomiędzy osiami. Przy tym samym poślizgu i nacisku tylko osie po mokrej stronie zmieniają siłę zgodnie z tabelą. Powtórz cofając. | M | B-183 | Nie |
| B-935 | Przespać ulewę i ruszyć o właściwej porze | `Core/RainTransition.cs`, `UI/CabDisplays/SolarClock.cs` | Na postoju przesuń zegar przez noc, opad i schnięcie. Porównaj godzinę, fazę i mokrość z symulacją krokową. Podczas skoku brak kilometrów i spalania przy wyłączonym silniku. | L | B-311, B-312 | Tak, dodać przewijanie czasu na postoju? |

## Audio, nawigacja i ustawienia

| ID | Cel gracza | Pliki | Odbiór offline | Rozmiar | Zależności | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-936 | Usłyszeć, po której stronie kabiny toczą się koła naczepy | `Gameplay/TruckAudioController.cs`, `Vehicle/Runtime/TrailerBody.cs` | Przy cofaniu po łuku przesuń źródło hałasu osi własnej naczepy z lewej na prawą stronę kabiny. Sprawdź zmianę znaku panoramy i brak skoku przy zmianie początku świata. | M | B-317 | Nie |
| B-937 | Odróżnić na GPS ten sam zjazd przed i po obsłudze firmy | `Core/Navigation/RouteTracker.cs`, `Core/Navigation/NavVoice.cs` | W planie dwa razy przejedź przez ten sam łącznik, raz do firmy i raz w trasę. Każdy przejazd daje własną zapowiedź. Cofnięcie w granicy histerezy nie daje trzeciej. | M | B-401, B-805 | Nie |
| B-938 | Odczytać dostępność stacji po zmianie profilu w menu | `UI/Skins/Modules/M06/TruckModel.cs`, `Gameplay/FuelQuote.cs` | Przy otwartym podglądzie przełącz z firmy o dodatnim saldzie na firmę bez środków. Przelicz dostępną kwotę i usuń poprzednią autoryzację w obu skórkach. Powrót odtwarza dane pierwszej firmy. | M | D102, D105 | Nie |
| B-939 | Przywrócić wyłącznie ustawienia sił kierownicy | `Input/WheelSettings.cs`, `Input/WheelDeviceProfile.cs` | Na dwóch profilach zmień siłę, osie i klawisze. Po resecie sił bieżącego profilu porównaj je z wartościami domyślnymi. Po restarcie pozostałe pola i drugi profil są identyczne z wejściem. | S | ADR 0263 | Nie |

## Koszt długiej sesji PC

| ID | Cel gracza | Pliki | Odbiór offline | Rozmiar | Zależności | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-940 | Uniknąć przycięcia od wielu identycznych przeliczeń GPS przy otwieraniu drogi | `UI/Navigation/RouteWorkQueue.cs`, `Gameplay/NavStreamFollower.cs` | Zgłoś serię zdarzeń Ready dla tej samej rewizji grafu i celu w jednej klatce. Policz wykonania przed i po. Oczekuj jednego rozwiązania, a po realnej zmianie grafu kolejnego. | M | B-801 | Nie |
| B-941 | Ograniczyć koszt zapisu przy długiej historii firmy | `Gameplay/DeliveryLedger.cs`, `Core/SaveCohort.cs` | Zapisz ten sam stan podczas kolejnych postojów. Zmierz serializowane bajty części Ledger. Bez nowego kwitu brak ponownej serializacji treści, po wypłacie jeden nowy zapis. Oba komplety muszą przejść odczyt. | L | B-907 | Nie |
| B-942 | Uniknąć skoku czasu klatki po otwarciu drogi dla ruchu | `Gameplay/Traffic/TrafficTick.cs`, `Gameplay/Traffic/TrafficProfiles.cs` | Po odblokowaniu kilku wlotów rozłóż tworzenie ciał według limitu z próby. Zmierz maksimum utworzeń na krok przed i po. Zachowaj limit i kolejność ID przy dwóch rytmach renderowania, bez odtwarzania odrzuconych prób. | M | AI 19–21 | Nie |

## Kontrola powtórzeń

Porównanie po zdarzeniu, stanie początkowym i wyniku próby. Z tabel i list pobrano unikalne ID z początku wiersza. S21 ma 253, S22 ma 45, S23–S27 kolejno 44, 45, 30, 30 i 46. Wspólne pliki są dopuszczalne. Poniżej najbliższe przypadki i różnica w odbiorze.

| Wcześniejszy zakres | Nowy warunek |
|---|---|
| S21 B-154–158, B-175, B-178 oraz S27 B-801–803 | B-901–904 zachowują wspólną aktywację, rozdzielają źródła popytu, wariant paczki i przestrzeń lokalnych ID. B-803 zmienia sam wczytywany kafel. |
| S21 B-161, S22 B-305–307, B-320–325, B-333 | B-905–908 sprawdzają kolizję numerów między rodzajami dokumentów, przerwany zakup, uszkodzoną treść zapisu i zaległe zdarzenie rampy. B-916 porównuje cały kurs po awarii zakupu z przejazdem kontrolnym. |
| S22 B-308–310, B-331–332, B-337 oraz S24 B-524 | B-917–925 dodają rozdział strumieni towaru, partie, historię trasy, statystyki pracy, podłoże podpór i zmianę dystrybutora. W B-917 nie ma ważenia. |
| S21 B-186–187, S22 B-334–335 | B-909–910 i B-926–929 wymagają tożsamości przystanku, utraty pozwolenia, zmiany organizacji, ogona autobusu, granicy popytu lub przerwania rozpoczętego manewru. |
| S21 B-070–079, B-183, B-190–191, S22 B-326–330 i B-345 | B-911 oraz B-930–935 sprawdzają sprzeczne bramki, moment po przesunięciu świata, uszkodzoną próbkę podczas gry, trzymanie łopatki, odciążenie kabiny, różne warunki pod osiami i przeskok przez noc. |
| S21 B-164–166, S22 B-314, B-339–342 | B-912–914, B-936–939 dotyczą odwrócenia siły, utraty impulsu między klatkami, biegu w trakcie synchronizacji, panoramy osi, powtórnej wizyty, autoryzacji i resetu sił. |
| S22 B-315, B-343–344, S27 B-845–846 | B-940–942 liczą wykonania planera, bajty ponownego zapisu i spiętrzenie tworzenia pojazdów. |
| Karty UI-01–18 z codex-ui-projekt-s25, szczególnie UI-08, 09, 12–14 i 16 | B-914, B-915 i B-938 doprowadzają nowe stany do istniejących ekranów. B-939 resetuje tylko siły urządzenia. Bez budowy kolejnego ekranu, motywu lub układu. |

## Propozycja fali 18

Karty w `artifacts/codex-game-backlog28-s25/zadania/`. Nazwa fali zgodna ze zleceniem. S26 i S27 pozostają oddzielnymi kolejkami.

1. Uruchomić B-901, B-902, B-904–914 po potwierdzeniu kontraktów bazowych. B-901 i B-902 uzgodnią tożsamość żądania. Dla B-906 i B-907 uzgodnić format odcisku przed integracją.
2. Po B-906 uruchomić B-915 na tym samym wyniku transakcji.
3. Po integracji uruchomić B-916. Przy porównaniu z #12/#13 lider wykorzysta tę samą kolejność wizyt i zdarzeń w playerze High, clear i overcast. Oddzielnie zebrać klatki i ślad Ready według ADR 0266. Próbę na makiecie i wynik playera raportować osobno.

