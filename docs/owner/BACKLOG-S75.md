# S75 · Fala 80 · Dostawa trybun modułowych na Podlasiu

Propozycja kursu z magazynu na stadion i z powrotem. Każda karta modeluje osobny etap na własnych danych. Podłączenie do gry pozostaje osobnym zadaniem.

Zaimplementuj czysty model Game.Gameplay.MODEL z typami zagnieżdżonymi. Dla tego kursu paletowego najpierw wywołaj CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown i Incompatible zwróć werdykt bez wyniku operacji. To jedyna zależność z gry. Nie korzystaj z innych kart.

Parametry z danych, przykłady WORKING_VALUE. Całkowite mm, g, grosze i minuty symulacji na ciągłej osi. Okna czasu [od, do), koniec obsługi dozwolony na granicy. Remisy po ID ordinal. Zachowaj kolejność zdarzeń i nie zmieniaj wejść. Sprawdź brak ID, powtórzone definicje, zakresy i przepełnienie. Odróżnij błędne dane od niewykonalności.

D102 obowiązuje bez zmian. PLN, stała cena paliwa z danych, oferty stałego klienta po 3 opłaconych dostawach, jedna firma na profil, raport o północy symulacji. Bez zapisu salda, UI, AI, świata, KTL, kierownic i migracji. D107 wymaga testów offline i przygotowania NUnit EditMode do zbiorczego odbioru.

| Karta | Model | Etap | Zachowanie i próba graniczna |
|---|---|---|---|
|B-5601|StandKitCount|Kompletność sektorów|Dla każdego sektora wyznacz liczbę pełnych modułów z dostępnych sztuk i dodatniej receptury. Podaj braki do zamówionej liczby modułów według części. Nadwyżka podpór w innym sektorze nie pokrywa braku.|
|B-5602|StandSeatRanges|Numeracja pakietów siedzisk|Dla każdego rzędu porównaj domknięte zakresy na paczkach z numeracją 1..N. Zwróć scalone odcinki braków, nakładek i numerów poza rzędem bez rozwijania numerów. Wspólny koniec to nakładka.|
|B-5603|StandDeckStack|Stos podestów|Zmieszczaj podesty w kolejności do pierwszego przekroczenia wysokości lub masy brutto. Uwzględnij paletę i przekładki tylko między podestami. Zwróć długość prefiksu i wszystkie wiążące przyczyny odmowy kolejnego elementu. Sprawdź równoczesne przekroczenie.|
|B-5604|StandRailCrate|Skrzynia na barierki|Dobierz najmniejszą objętościowo skrzynię mieszczącą cały spięty pakiet z luzem z każdej strony i limitem masy netto. Dopuść tylko obrót w poziomie. Zwróć ID i orientację, preferuj brak obrotu przy dwóch dopasowaniach. Sprawdź dopasowanie na styk.|
|B-5605|StandStairPairs|Pary schodów bocznych|Połącz lewe i prawe pakiety według wersji i wysokości, w grupach po kolejnych ID ordinal. Zwróć pary i samotne ID. Jednakowa wysokość przy różnych wersjach nie wystarcza.|
|B-5606|StandBayAccess|Dostęp do palet od drzwi|Dla każdego toru podanego od drzwi wykryj pierwszą paletę zasłaniającą wcześniejszy rozładunek. Zwróć parę z najbliższą głębszą paletą o niższym numerze postoju. Równe numery i osobne tory nie blokują.|
|B-5607|StandForkliftSlot|Wspólne okno rozładunku|Znajdź najwcześniejszy ciągły termin po przyjeździe w dostępności wózka i ekipy. Scal stykające się okna tego samego zasobu. Zwróć początek, koniec i czekanie lub brak terminu. Nie sumuj przerwanych okien.|
|B-5608|StandGateChoice|Wjazd na stadion|Odfiltruj bramy według wymiarów zestawu z zadanymi zapasami łącznymi i masy brutto. Spośród dostępnych wybierz najkrótszy dojazd w metrach. Zwróć ID i przyczyny odrzucenia pozostałych niedostępnych bram. Sprawdź równość limitów i remis.|
|B-5609|StandBufferPeak|Zajętość placu odkładczego|Dla przedziałów składowania palet i ich liczby miejsc oblicz szczyt, pierwszy moment szczytu i najwcześniejsze przekroczenie pojemności. Zwolnienie i przyjęcie w tej samej minucie rozlicz łącznie. Obsłuż pusty plac.|
|B-5610|StandSectionReady|Kolejność wydawania sektorów|Dla sektorów z listami wymaganych palet wyznacz chwilę pełnej dostępności jako najpóźniejszy pierwszy skan wymaganej palety. Posortuj gotowe sektory po czasie, dla reszty zwróć brakujące ID. Powtórny skan nie opóźnia wydania.|
|B-5611|StandRainDelay|Przerwy w pracy ekipy|Od wskazanego startu odlicz potrzebne minuty czynnej obsługi z pominięciem unii przerw pogodowych podanych przez scenariusz. Zwróć koniec i stracone minuty. Sprawdź start w przerwie i koniec dokładnie na jej początku.|
|B-5612|StandSplitReceipt|Odbiór częściowy podestów|Rozlicz kolejno przyjęcia i odmowy względem liczby wysłanej na sektor. Zwróć przyjęte, do zwrotu i nierozliczone sztuki. Identyczny ponowiony dokument pomiń, sprzeczny lub przekraczający wysyłkę odrzuć bez częściowego księgowania.|
|B-5613|StandEmptyNest|Powrót pustych ram|W każdej rodzinie ram policz minimalną liczbę stosów i ich wysokości z wysokości pierwszej ramy, dodatniego przyrostu, limitu sztuk i prześwitu. Wypełniaj do limitu przed następnym stosem. Sprawdź niepodzielną partię i zbyt wysoką pierwszą ramę.|
|B-5614|StandPickupWait|Oczekiwanie po zawodach|Demontaż zaczyna się po późniejszym z wyjścia publiczności i przybycia ekipy. Każda kolejna partia ma własny czas demontażu i załadunku. Jeden samochód ładuje kolejno gotowe partie równolegle z dalszym demontażem. Podaj sumę czekania auta i odjazd. Sprawdź przerwę między partiami.|
|B-5615|StandRentalDays|Rozliczenie nośników o północy|Dla wydanych nośników policz sztuki pozostające poza bazą na wskazaną północ i koszt według stawki za sztukę w groszach. Uwzględnij częściowe zwroty, wydanie od chwili wydania i zwrot dokładnie o północy przed naliczeniem. Odrzuć nadmiar zwrotów. Bez zmian salda.|
