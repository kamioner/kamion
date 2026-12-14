# BACKLOG-S23 · Jazda po Podlasiu na PC

Propozycja z 14.12.2026 na podstawie `1c6849a17`. Priorytetem jest powrót z ładunkiem do Białegostoku bez restartu jazdy. Najpierw sprawdzamy, czy po kolejnym wjeździe do tej samej miejscowości gra nadal rozpoznaje trasę, utrzymuje drogę pod naczepą i pamięta klienta. Potem dokładamy ruch i kolejne relacje przewozowe.

## Granice odbioru

- [Wizja](../01_WIZJA_I_ZAKRES.md) i [etapy](../03_ETAPY_I_BRAMKI.md) wiążą fizykę z laboratorium etapów 1–2, streaming z etapem 4, dostawy i ruch z etapem 5. Etapy 6–9 to rozszerzanie zasięgu. Tutaj nawet przejazd przez całe województwo oznacza próbę na grafie zastępczym. Świat nie jest zaimportowany.
- [Architektura](../10_ARCHITEKTURA_I_DLC.md) przewiduje regiony dostarczane z buildem. Używamy lokalnych identyfikatorów i danych w pamięci. `TileGraph` zawiera kafle, portale i korytarze, a `WorldStreamer.Init` umożliwia test na ręcznie złożonym grafie. [ADR 0288](../adr/0288-petla-s8-dw671-tykocin.md) daje przebieg odniesienia. D98 pozostawia ostrzeżenie na moście. Próba pętli nie zmienia trasy domyślnej.
- [Decyzje D102 i D103](../11_DECYZJE_WLASCICIELA.md) obowiązują bez kolejnego głosowania. Jedna firma na profil, PLN, stała cena paliwa z danych, nowe oferty po trzech opłaconych dostawach, doba zamykana o północy symulacji. `DeliveryLedger.Read()` zwraca definicje i wpłaty, więc przypisanie klienta wymaga osobnego słownika. `RefuelVolume.Calculate` wyznacza faktyczną dolewkę. AI działa wyłącznie w laboratorium, bez pieszych i zaparkowanych aut. B-334/335 pozostają pierwszym etapem integracji ruchu.
- [Projekt HUD](../design/HUD-MENU-PC-0283.md) i ADR 0283 wyznaczają formaty ekranu, fokus i czytelność. Dla wdrożeń wizualnych obowiązuje docs/06, High clear i overcast, kontrola PNG przed i po. Dla wydajności obowiązuje ADR 0266. Próba syntetyczna nie zamyka bramki Windows Player.
- Źródła typów placów w [research/podlasie](../../research/podlasie) to `WYNIKI.md` dla Zambrowa A, Grajewa przy Wiórowej, Bielska B i Siemiatycz przy Armii Krajowej oraz `README.md` dla Sokółki A i Hajnówki C. Firmy fikcyjne. Powiązania handlowe, geometria, dostęp HGV i adres w Siemiatyczach są `UNVERIFIED`. Parametry prób i rozmiary S/M/L to `WORKING_VALUE`. S oznacza pojedynczą regułę, M współpracę reguł lub stan w czasie, L integrację systemów.
- Ścieżki względem `game/Assets/_Project/`. Znak + wskazuje proponowany nowy plik obok pliku odniesienia. Każdy test trafia do `Tests/EditMode/<nazwa>Tests.cs` lub odpowiedniej sceny laboratoryjnej Unity. B-401–415 mają własne moduły i testy bez zmian plików odniesienia. Kolejne pozycje wskazują miejsce integracji. „Nie” dotyczy opisanego zakresu prób. „Tak” zatrzymuje wdrożenie do rozstrzygnięcia pytania.


## Fala 18 · moduły do niezależnego odbioru

| ID | Cel gracza | Pliki | Odbiór offline lub w Unity | Rozmiar | Zależności | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-401 | Wrócić do Białegostoku bez utraty dalszej trasy | `World/Runtime/Streaming/TileGraph.cs`, + `LapCursor.cs` | Na grafie Białystok → S8 → Jeżewo → DW671 → Tykocin → Białystok → S8 rozróżnij kolejne wystąpienia tego samego kafla. Powtórzony sygnał wejścia nie przesuwa kursora, po domknięciu pętli wskazuje on drugi wyjazd na S8. | M | ADR 0288 | Nie |
| B-402 | Nie stracić podłoża pod naczepą na granicy wsi | `World/Runtime/Streaming/StreamingPolicy.cs`, + `AxleResidency.cs` | Podaj osobne zbiory kafli pod osiami ciągnika i naczepy. Przy przejeździe A→B i cofnięciu B→A oba pozostają chronione przed zwolnieniem do zejścia ostatniej osi. Bez naczepy A odzyskuje zwykły priorytet. | M | ślady osi | Nie |
| B-403 | Po pomyłce na rozjeździe wczytać właściwą odnogę | `World/Runtime/Streaming/RouteLinks.cs`, + `BranchDemand.cs` | Dla rozwidlenia wieś/miasto zmień cel podczas pobierania wsi. Spóźniona odpowiedź dla wsi nie zajmuje miejsca miasta w kolejce dalszych żądań. Wspólny dojazd ma jedno żądanie. | M | graf z rozjazdem | Nie |
| B-404 | Rozpoznać kolejną wieś mimo powtarzających się nazw | `Core/Navigation/RoutePlanner.cs`, + `TownPassage.cs` | Na trasie przez dwa różne ID o tej samej nazwie scal sąsiednie fragmenty jednej wsi. Zachowaj drugą wieś i ponowny wjazd do pierwszej po odcinku poza zabudową. Odwróć kierunek i porównaj kolejność. | S | syntetyczne granice | Nie |
| B-405 | Sprawdzić komu firma już dowoziła towar | `Gameplay/DeliveryLedger.cs`, + `PaidClients.cs` | Zbuduj zestawienie ostatnio obsłużonych klientów z historii i mapy definicja→klient. Dwie definicje tego samego klienta dają jeden wiersz z sumą PLN. Pomiń nieopłacony kurs, osieroconą wpłatę pokaż osobno. Saldo bez zmian. | M | D102 | Nie |
| B-406 | Znaleźć fracht powrotny do bazy bez pustego powrotu | `Gameplay/CompanyDirectory.cs`, + `BackhaulIndex.cs` | Z dostępnych ofert A→B, B→A, C→A i zablokowanej B→A po dostawie w B wskaż tylko dostępną B→A. Zmiana bazy na C daje pusty wynik. Bez rezerwacji i zmian cen. | S | D102, lista dostępnych ofert | Nie |
| B-407 | Przed tankowaniem poznać maksymalny koszt dolewki | `Gameplay/RefuelVolume.cs`, + `FuelQuote.cs` | Dla żądania większego od wolnej pojemności wyceń wyłącznie mieszczącą się objętość w PLN. Zmień cenę w danych i powtórz. Pełny bak daje zero, brak ceny daje brak wyceny. Bez zapisu transakcji. | S | D102, cena z danych | Nie |
| B-408 | Wybrać właściwe stanowisko mleczarni w Zambrowie | `Gameplay/DeliveryFlow.cs`, + `DockModes.cs` | W fikcyjnym zakładzie rozdziel przyjęcie mleka z cysterny i wydanie palet chłodni. Zamiana stanowisk odrzuca obie operacje. Poprawne kombinacje zwracają osobne ID miejsca i kierunek przepływu. | S | Zambrów A, dane testowe | Nie |
| B-409 | Podstawić naczepę bokiem pod wiatę w Grajewie | `Gameplay/DockEnvelope.cs`, + `SideBay.cs` | Na prostokącie wiaty sprawdź dostęp do oznaczonego boku naczepy. Obrót o pół obrotu zachowuje obrys, ale blokuje dostęp. Odsłonięcie właściwego boku przywraca odbiór płyt. | M | Grajewo, Wiórowa | Nie |
| B-410 | Wyjechać zestawem z firmy w lukę między autami | `Gameplay/DrivingLabLayout.cs`, + `MergeGap.cs` | Na testowym wyjeździe z Dojlid porównaj przedziały zajęcia pasa przez AI i cały zestaw gracza. Luka wystarczająca tylko dla kabiny odpada. Po przejeździe ostatniego auta wskaż wolny przedział także dla naczepy. | M | D103, ślady syntetyczne | Nie |
| B-411 | Przejechać skrzyżowanie bez utknięcia za AI | `Gameplay/DrivingLabLayout.cs`, + `SignalExit.cs` | Na makiecie z sygnalizatorem AI czeka mimo zielonego przy zajętym wylocie. Po zwolnieniu wjeżdża raz, a po zmianie na czerwone opuszcza skrzyżowanie. Następne auto czeka przed linią. Porównaj ślad z docs/traffic/B-187.md do pierwszego enter. Kontynuuj symulację obu aut po enter. | M | D103, sygnały testowe | Nie |
| B-412 | Uniknąć ciągłego przełączania biegów na podjeździe | `Vehicle/Physics/Components/AmtController.cs`, + `ShiftHunt.cs` | Dodaj do prób AMT detektor sekwencji góra–dół–góra bez zmiany żądania kierowcy. Ślad z oscylacją daje jedno zgłoszenie z numerami biegów, redukcja po kickdownie i ręczna zmiana nie dają żadnego. | S | ślad AMT | Nie |
| B-413 | Słyszeć wodę spod kół także po ustaniu opadu | `Audio/AmbientAudio.cs`, + `SprayTail.cs` | Wyznacz obwiednię szumu opon z prędkości i mokrości jezdni. Po wyłączeniu deszczu na mokrej drodze sygnał trwa, przy wysychaniu maleje, przy postoju zanika. Porównaj próbki bez urządzenia audio. | S | dane RoadWetness | Nie |
| B-414 | Zachować plan objazdu po zamknięciu gry | `Core/DriveCheckpoint.cs`, + `RouteBookmark.cs` | Zapisz w osobnym pliku tymczasowego profilu uporządkowane ID przystanków z powtórzeniami i indeks wizyty. Po odczycie drugie wystąpienie nadal jest drugie. Uszkodzenie planu nie zmienia checkpointu jazdy. | M | lokalne ID wizyt | Nie |
| B-415 | Wykryć zbyt późne doładowanie drogi przed zestawem | `World/Runtime/Streaming/WorldStreamer.cs`, + `PortalReserve.cs` | Połącz chwile żądania, gotowości kolizji i dojazdu przedniej osi po ID portalu, kierunku i numerze wizyty. Policz zapas czasu jako dojazd minus gotowość. Spóźnienie daje wynik ujemny, brak gotowości osobny stan. Spóźniona odpowiedź z poprzedniego okrążenia nie maskuje braku. | S | ADR 0266, ślad w pamięci | Nie |

## Ciągły przejazd i sieć przewozów

| ID | Cel gracza | Pliki | Odbiór offline lub w Unity | Rozmiar | Zależności | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-416 | Przejechać pętlę Tykocina bez ekranu startu | `World/Runtime/Streaming/WorldStreamer.cs` | W Unity zainicjuj WorldStreamer.Init na atrapach regionów z B-401. Przejedź przez domknięcie i kolejny wyjazd. Zachowaj instancję pojazdu, aktywny kurs i ciągłość drogomierza. Most D98 daje ostrzeżenie bez przymusowego objazdu. | L | B-401–403, D98 | Nie |
| B-417 | Odbić w boczną drogę i wrócić na trasę przez wieś | `Gameplay/NavStreamFollower.cs` | Zjedź z korytarza na boczny kafel bez celu GPS i wróć innym portalem. W obu kierunkach podłoże jest gotowe przed otwarciem przejazdu. Brak bocznej sceny zamyka tylko odnogę. | L | B-402–403 | Nie |
| B-418 | Zaplanować długi przejazd przez całe Podlasie | `Core/Navigation/RoutePlanner.cs` | Połącz syntetyczne podgrafy sześciu miast z researchu przez węzły wiejskie i Białystok. Dla każdej pary miast sprawdź ciągłość końców krawędzi. Odłącz jeden podgraf i zwróć brak połączenia zamiast skoku. | L | B-404, katalog regionów | Nie |
| B-419 | Wrócić z dostawy do innego oddziału firmy w Białymstoku | `Gameplay/CompanyDirectory.cs` | W fikcyjnej sieci Dojlidy i druga baza mają wspólnego klienta i różne magazyny. Po zmianie oddziału pokaż właściwy adres zwrotu przy zachowaniu historii klienta. | M | B-405 | Tak. Czy wprowadzić oddziały klienta? |
| B-420 | Przewieźć nabiał z Sokółki do magazynu w Bielsku Podlaskim | `Gameplay/DeliveryFlow.cs` | Połącz Sokółkę A i Bielsk B w próbny kontrakt. Tylko wydanie palet do chłodni i przyjęcie przy doku magazynu zamykają obieg. Sklep obok odrzuca dostawę. | M | B-408, katalog fikcyjnych firm | Nie |
| B-421 | Zabrać opakowania zwrotne z Siemiatycz | `Gameplay/DeliveryLedger.cs` | Na fikcyjnym placu mrożonek wymień pełne skrzynie na puste. Powtórzenie odbioru z tym samym ID nie zwiększa stanu. Zwrot w bazie zeruje stan bez drugiej wypłaty. | M | B-406 | Tak. Czy śledzić opakowania? |
| B-422 | Zebrać mleko ze wsi przed zjazdem do Hajnówki | `Gameplay/DeliveryFlow.cs` | Na trasie dwóch gospodarstw i mleczarni C każda częściowa dostawa do cysterny zmniejsza wolną pojemność. Ponowny wjazd nie powiela partii. Zakład przyjmuje sumę partii. | L | B-408 | Tak. Czy dodać przewozy wielopunktowe i cysternę? |
| B-423 | Zobaczyć regularność pracy dla kontrahenta | `Gameplay/DeliveryLedger.cs` | Pogrupuj opłacone kursy klienta według dni symulacji. Dwie wpłaty jednego dnia dają jeden aktywny dzień. Pusta doba przerywa serię, bez wpływu na próg D102. | M | B-405, B-325 | Nie |
| B-424 | Porównać opłacalność dwóch ofert przed wyjazdem | `Gameplay/RefuelVolume.cs` | Przy zadanym zużyciu i dystansie wraz z pustym dojazdem odejmij szacowany koszt paliwa od zapłaty. Brak danych zużycia ukrywa ranking. Porównanie nie księguje wydatku. | M | B-407, D102 | Nie |
| B-425 | Wybrać własny cel przychodu firmy | `Gameplay/DeliveryLedger.cs` | Ustaw cel PLN dla profilu. Opłacony kurs przesuwa wskaźnik raz, zakup paliwa nie umniejsza przychodu. Zmiana celu zachowuje historię i nie przyznaje nagrody. | M | B-324, D102 | Tak. Czy dodać cele kariery? |

## Place i ruch uliczny

| ID | Cel gracza | Pliki | Odbiór offline lub w Unity | Rozmiar | Zależności | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-426 | Podjechać stroną wlewu do dystrybutora | `Gameplay/RefuelVolume.cs` | Na makiecie stacji wąż sięga bliższego wlewu. Przeszkoda lub obrócenie zestawu poza zasięg blokuje rozpoczęcie. Przestawienie przywraca możliwość tankowania bez wcześniejszego naliczenia. | M | B-333, kotwica wlewu | Nie |
| B-427 | Wybrać na parkingu stanowisko z wyjazdem na wprost | `Gameplay/DrivingLabLayout.cs` | Dla dwóch mieszczących zestaw zatok przeprowadź obrys po ścieżce wyjazdu. Słupek przecinający tor tyłu naczepy wyklucza tylko jedną z nich. Usunięcie słupka przywraca wybór. | M | B-309, próbki obrysu | Nie |
| B-428 | Minąć ruch przeciwny na zwężeniu we wsi | `Gameplay/DrivingLabLayout.cs` | Przy dwóch zgłoszeniach AI z przeciwnych końców odcinka przyznaj wjazd tylko jednemu. Zwolnij przejazd po zejściu tyłu. Zamiana kolejności obiektów w scenie nie zmienia zwycięzcy remisu. | M | D103, po B-334 | Nie |
| B-429 | Skręcić w lewo za autem przepuszczającym ruch z przeciwka | `Gameplay/DrivingLabLayout.cs` | Przy przecięciu torów AI ustępuje jadącemu prosto, po zwolnieniu kończy skręt. Równoległy ruch bez punktu kolizji nie zatrzymuje skrętu. | M | B-410, D103 | Nie |
| B-430 | Nie widzieć znikającego auta na granicy miejscowości | `World/Runtime/Streaming/WorldStreamer.cs` | Przekaż jadący pojazd AI między dwiema scenami addytywnymi. Po cofnięciu gracza przez granicę policz jedną instancję z tym samym ID, kierunkiem i postępem po pasie. | L | B-416, B-334 | Nie |

## Prowadzenie zestawu i warunki jazdy

| ID | Cel gracza | Pliki | Odbiór offline lub w Unity | Rozmiar | Zależności | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-431 | Utrzymać ciąg na falującym podjeździe | `Vehicle/Physics/Components/AmtController.cs` | Zachowaj istniejący anti-hunting AMT. Tylko jeśli B-412 odtworzy oscylację przy zmiennej pochyłości, porównaj wariant z filtrem pochylenia na tym samym śladzie. Liczba nawrotów maleje bez opóźnienia ochrony obrotów i ręcznej zmiany. | M | B-412 | Tak. Czy zmienić charakterystykę AMT po próbie? |
| B-432 | Poczuć różnicę między paletami przy siodle i przy drzwiach | `Vehicle/Physics/TrailerModel.cs` | Przesuń ten sam ładunek ku tyłowi. W stanie ustalonym reakcja na siodle spada, na osiach naczepy rośnie. Porównaj sumę z ciężarem w tolerancji solvera. | M | B-318, dane środka masy | Nie |
| B-433 | Przejechać zestawem przez lokalną kałużę | `Vehicle/Runtime/UnityGroundQuery.cs` | Zadaj mokry fragment tylko pod prawym kołem naczepy. Rejestruj współczynnik kontaktu każdego koła przy wjeździe i wyjeździe. Koła ciągnika pozostają na suchej charakterystyce. | M | B-311, mapa testowa | Nie |
| B-434 | Dokończyć ruch wycieraczek po ustaniu opadu | `Vehicle/Runtime/WiperDrive.cs` | Dodaj tryb pojedynczego przetarcia po oprysku. Impuls podczas powrotu zleca najwyżej jeden dodatkowy cykl. Po zakończeniu pióra parkują, tryb ciągły ma pierwszeństwo. | S | sygnał oprysku | Nie |
| B-435 | Przejechać o świcie bez migania świateł automatycznych | `Vehicle/Runtime/TruckLights.cs` | Na śladzie jasności z chwilowym cieniem pod wiaduktem policz przełączenia. Stabilny świt wyłącza światła automatyczne raz, cień ich nie przełącza, ręczne włączenie działa od razu. | M | B-312 | Tak. Czy udostępnić tryb automatyczny? |

## Informacja w kabinie, zapis i płynność

| ID | Cel gracza | Pliki | Odbiór offline lub w Unity | Rozmiar | Zależności | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-436 | Odczytać nazwę mijanej wsi z kabiny | `UI/Navigation/MiniMapView.cs` | Pokaż nazwę z B-404 w trybie rozszerzonym. Na makietach 16:9 i 32:9 długa polska nazwa nie przykrywa polecenia skrętu. Po wyjeździe znika. Tryb minimalny bez zmian. | M | B-404, ADR 0283 | Nie |
| B-437 | Widzieć kolejność miejscowości i postęp pętli na mapie | `UI/Navigation/FullMapView.cs` | Zaznacz bieżącą wizytę w powtarzającym się mieście. Przewijanie listy padem nie przesuwa kursora jazdy. Po zawróceniu pokaż nową kolejność i zachowaj cel. | M | B-401, B-404 | Nie |
| B-438 | Porównać oferty w PLN bez zamykania mapy | `UI/Navigation/FullMapView.cs` | Wyświetl osobno przewidywany wynik i zapłatę. Zmień ofertę klawiaturą i padem. Przy braku estymaty usuń poprzedni wynik, zachowaj zapłatę i fokus. | M | B-424, ADR 0283 | Nie |
| B-439 | Usłyszeć przejazd auta obok otwartego wyjazdu | `Audio/AmbientAudio.cs` | Przeprowadź syntetyczne źródło AI z lewej na prawą. Energia kanałów zmienia przewagę zgodnie z pozycją słuchacza, po przekazaniu B-430 nie ma drugiego głosu. | M | B-430, własny sygnał | Nie |
| B-440 | Rozróżnić deszcz na dachu i szum mokrej jezdni | `Gameplay/TruckAudioController.cs` | Na postoju w deszczu słychać dach, po ruszeniu dochodzą opony. Po ustaniu opadu pozostają opony. Zmiana kamery nie restartuje obwiedni. Dołącz rozdzielone przebiegi. | M | B-413 | Nie |
| B-441 | Odzyskać trasę po przerwanym zapisie planu | `Core/DriveCheckpoint.cs` | Przerwij zapis między przygotowaniem pliku a podmianą. Po restarcie odczytaj ostatni kompletny plan właściwego profilu. Nie dołączaj osieroconych fragmentów do nowej trasy. | M | B-414 | Nie |
| B-442 | Zapamiętać wybór widoku listy miejscowości na PC | `Core/Settings/PcSettingsData.cs` | Zapisz zwinięcie listy B-437 i odczytaj po restarcie. Starszy JSON bez pola zachowuje dotychczasowy układ, reset przywraca domyślny widok bez wyczyszczenia planu. | S | B-437, magazyn ustawień PC | Nie |
| B-443 | Utrzymać płynność podczas jazdy przez gęste miasteczka | `World/Runtime/Streaming/StreamingPolicy.cs` | Przy syntetycznym przekroczeniu budżetu odłóż odległe dekoracje przed podłożem pod osiami. Po ustaniu presji przywróć je bez powielania żądań. Porównaj maksymalną sumę kosztów przed i po. | L | B-402, B-415 | Nie |
| B-444 | Przejeżdżać kolejne okrążenia bez narastania liczby obiektów | `World/Runtime/Streaming/WorldStreamer.cs` | Po rozgrzewce porównaj na tej samej granicy kolejnych okrążeń liczbę aktywnych scen, subskrypcji i uchwytów ładowania. Po opróżnieniu kolejki wracają do poziomu odniesienia, również po anulowaniu odnogi. | M | B-416–417 | Nie |

## Sprawdzenie względem S21 i S22

W migawce bazowej filtr `^\| B-\d{3} \|` daje 253 wiersze [S21](BACKLOG-S21.md) i 45 [S22](BACKLOG-S22.md). Porównanie ID uzupełnia przegląd zakresów i kryteriów najbliższych pozycji. Poniżej różnice, które mają pozostać widoczne w odbiorze.

| Nowe | Najbliższe wcześniejsze | Co rozstrzyga nowy test |
|---|---|---|
| 401–404, 416–418 | 154–158, 175–178, 211–212, 321, 331 | Powrót na ten sam kafel w jednej sesji, ochrona wielu osi, zmiana odnogi i łączenie podgrafów zamiast badania pojedynczego szwu lub dostępności startu. |
| 405–407, 419, 423–425 | 161, 305, 310, 322–325, 333 | Odczyt historii po kliencie, fracht powrotny, prognoza przed zakupem, aktywne dni i cel gracza. Nie tworzą drugiego księgowania ani nowych progów lojalności. |
| 408–409, 420–422, 426–427 | 040, 209, 302–304, 309, 317–319, 331–333 | Kierunek obsługi towaru, dostęp boczny, obieg opakowań, partie, zasięg węża i tor wyjazdu wykraczają poza zgodność naczepy i obrysu. |
| 410–411, 428–430 | 186–187, 334–335 | Gracz szuka luki w potoku AI. Po pierwszym zezwoleniu ze śladu B-187 pojazdy kończą przejazd i reagują na zmianę fazy. Dochodzi zwężenie, lewoskręt i przekazanie auta między scenami. |
| 412, 431–435 | 071–079, 181–185, 244–248, 311, 318, 326–330 | Oscylacja AMT, przesunięcie tej samej masy, lokalny kontakt koła, impuls piór i automat świateł mają oddzielne obserwacje. |
| 413, 436–440, 442 | 098–105, 164–166, 188–193, 230–233, 336–342 | Nazwy i wizyty na trasie, estymata marży, przestrzenny ruch źródła i rozdzielenie mokrej drogi od opadu. |
| 414, 441 | 160, 306–307, 320, 337, 345 | Osobny trwały plan wielu wizyt i awaria jego zapisu, niezależne od pozycji fizycznej i pojedynczego postoju. |
| 415, 443–444 | 223–226, 249–253, 315, 343–344 | Zapas czasu gotowości kolizji względem osi, priorytet pamięci pod presją i stan rezydentny po kolejnych okrążeniach. |

## Propozycja fali 18

Zlecić B-401–415 z katalogu `artifacts/codex-game-backlog23-s25/zadania/`. Najpierw porównać wyniki B-401–403 i B-415 na tej samej kolejności wizyt, potem uruchomić B-416. B-404 i B-414 dostarczą danych dla B-437. B-405–409 zasilą próby przewozów. B-410–411 można testować na śladach przed dołączeniem do B-334/335. B-412 warunkuje sens B-431, a B-413 poprzedza miks B-440. Żadna karta fali nie wymaga zapisu do wspólnego pliku wykonawczego.
