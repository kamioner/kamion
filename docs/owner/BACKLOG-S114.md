# S114 · Fala 119 · Wspólna wypalarnia na Podlasiu

Gracz zbiera palety z pracowni garncarskich, dowozi je przed zamknięciem zapisów na wypał i planuje kurs powrotny z gotowymi serwisami. Każda karta dostarcza samodzielny model na jawnych danych fikcyjnego zlecenia. Połączenie modeli z grą wymaga osobnego zadania.

Czysty C# w Game.Gameplay, pomocnicze typy zagnieżdżone. Jedyna zależność projektowa to game/Assets/_Project/Gameplay/CargoFit.cs do odczytu. Przed obliczeniem dla kursu paletowego wywołaj CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown i Incompatible zwróć werdykt bez wyniku. Nie zmieniaj wejścia. Rozróżnij błędne dane i niewykonalność. Sprawdź zakresy, przepełnienia, unikalność definicji i odwołania. Zachowaj kolejność zdarzeń, pozostałe remisy rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i ciągłe całkowite minuty symulacji z oknami [od, do). Parametry z danych, przykłady WORKING_VALUE.

D102 przewiduje PLN, stałą cenę paliwa z danych, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedną firmę na profil i raport o północy symulacji. Bez zmian UI, skórek, ruchu AI, scen, świata, KTL, kierownic i zapisu gry. D107 przewiduje testy offline i zbiorczy odbiór Unity.

## B-9501 · Odbiór z pracowni · PotteryRunPickup

Dla każdej pracowni wybierz najwcześniejszy postój po dojeździe i gotowości całej partii. Zwróć czas oczekiwania i koniec załadunku lub odmowę. Koniec dokładnie przy zamknięciu mieści się w oknie.

## B-9502 · Przegrody na kubki · PotteryRunCells

Oblicz pojemność prostokątnej tacy dla jednakowych kubków w siatce z przegrodami między sąsiadami. Uwzględnij ucho w szerokości i wybierz lepszą z dwóch jednolitych orientacji. Przy remisie zachowaj orientację wejściową. Pojedyncza komórka nie wymaga przegrody.

## B-9503 · Tace dla partii · PotteryRunTrays

Rozdziel sztuki według pracowni i serii, sumując wiersze tej samej pary. Zwróć potrzebne tace i wolne miejsca na ostatniej przy zadanej pojemności. Dwie niepełne serie jednej pracowni nie mogą dzielić tacy.

## B-9504 · Wysokość stojaka · PotteryRunStack

Policz najdłuższy kolejny fragment od początku listy tac mieszczący się nad podstawą pod limitem wysokości. Dodaj dystanse tylko między poziomami. Zwróć pozostały luz i pierwszą odrzuconą tacę. Nie pomijaj za wysokiej tacy na rzecz niższej za nią.

## B-9505 · Masa kursu · PotteryRunWeight

Zsumuj tary stojaków i tac oraz masy sztuk z przypisanych partii. Podaj masę brutto każdego stojaka i podpisaną rezerwę ładowności auta. Pusty stojak też obciąża pojazd. Rezerwa zero oznacza zgodność.

## B-9506 · Dostęp do stojaków · PotteryRunAccess

Dla każdego rzędu od drzwi w głąb porównaj kolejność stojaków z planem rozładunku. Wskaż dla każdego stojaka najbliższą przed nim przeszkodę przeznaczoną na późniejszy stop. Stojaki dla tego samego przystanku nie blokują się wzajemnie.

## B-9507 · Przydział do wypału · PotteryRunBatch

Przypisz niepodzielne partie w kolejności zgłoszeń do najwcześniejszego zgodnego programu z wolnymi miejscami i terminem przyjęcia po przyjeździe. Zwróć pozostałe miejsca i listę oczekujących. Przyjazd w chwili zamknięcia zapisów wyklucza sesję. Odrzucona partia nie zużywa miejsc.

## B-9508 · Przekazanie w wypalarni · PotteryRunTransfer

Porównaj manifest i skany tac przy przekazaniu. Zwróć brakujące, obce i powtórzone identyfikatory oraz liczbę unikalnych zgodnych tac. Powtórzony obcy skan trafia do obu list ostrzeżeń tylko raz.

## B-9509 · Gotowość do powrotu · PotteryRunRelease

Z danych o zakończeniu sesji, umownym czasie oczekiwania i zatwierdzeniu kontroli wyznacz najwcześniejszy wspólny odbiór wszystkich partii stojaka. Wypisz partie bez zatwierdzenia. Bez choć jednej wymaganej zgody nie podawaj terminu. Późniejsza kontrola przesuwa odbiór.

## B-9510 · Dobieranie pokrywek · PotteryRunPairs

W każdej serii maksymalizuj liczbę par naczyń i pokrywek przy zadanej tolerancji bezwzględnej średnic. Sortuj obie listy rosnąco i łącz najmniejsze zgodne, odrzucając za mały element. Zwróć pary i reszty. Różnica równa tolerancji jest dopuszczalna. Identyczne średnice z obcych serii nie tworzą par.

## B-9511 · Serwisy na zamówienie · PotteryRunSets

Z zapasu zaakceptowanych naczyń według wzoru i typu wydziel pełne serwisy według receptury, do limitu zamówienia. Podaj resztę i braki do realizacji całego zamówienia. Nadmiar talerzy innego wzoru nie zastępuje brakującego talerza.

## B-9512 · Ładunek powrotny · PotteryRunBackhaul

Na ustalonej trasie po każdym rozładunku dobierz całe puste stojaki w kolejności zgłoszeń do limitu masy i miejsc. Pomijaj niemieszczące się. Zwróć przyjęte i pozostawione ID oraz stan po każdym postoju. Zwolnione miejsce można wykorzystać na tym samym postoju. Pobrany stojak pozostaje do końca.

## B-9513 · Zwrot tac właścicielom · PotteryRunCustody

Odtwórz stan tac z rejestru wydań i zwrotów według pracowni. Wskaż pierwszą niedozwoloną operację i stan tuż przed nią. Początkowo wszystkie tace są u właścicieli. Zwrot do innej pracowni przerywa przetwarzanie. Po poprawnym zwrocie wolno ponowić wydanie.

## B-9514 · Fracht za oba kierunki · PotteryRunFreight

Policz należność za kurs według taryfy podstawowej, liczby pełnych i rozpoczętych jednostek masy w każdym kierunku i jednorazowego rabatu za oba niepuste odcinki. Ogranicz wynik od dołu do zera. Zaokrąglaj liczbę jednostek osobno dla każdego kierunku. Zerowa masa nie nalicza jednostki.

## B-9515 · Rozliczenie pracowni · PotteryRunClosing

Dla wskazanej doby symulacji zestaw według pracowni opłacone przewozy i zwroty opłat jako osobne sumy i saldo. Użyj czasu księgowania i unikalnego ID operacji. Zwrot po północy za wcześniejszy kurs obniża saldo nowego dnia, które może być ujemne.
