# S97 · Fala 102 · Objazdowy minigolf na Podlasiu

Propozycja scenariusza. Gracz dowozi palety z modułami torów na festyny, reaguje na zamknięcie wjazdu i rozlicza zwroty. Każda karta przyjmuje własny opis kursu. Podłączenie modeli do gry wymaga osobnego zadania.

Każdy model to niezależny czysty C# w Game.Gameplay z typami zagnieżdżonymi. Użyj wyłącznie biblioteki standardowej oraz scalonego Gameplay/CargoFit.cs. Najpierw CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown lub Incompatible zwróć werdykt bez wyniku operacji. Dane od wywołującego pozostają niezmienione. Odróżnij błędne dane od niewykonalności. Kontroluj ID, zakresy, duplikaty definicji i przepełnienia. Zachowaj kolejność zdarzeń, pozostałe remisy rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i ciągłe minuty symulacji. Okna [od, do) pozwalają zakończyć obsługę na granicy. Parametry z danych, przykłady WORKING_VALUE.

D102 obowiązuje w całej fali. PLN, stała cena paliwa z danych, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedna firma na profil i raport o północy symulacji. Bez zapisu gry, UI, AI, świata, KTL, kierownic i migracji. D107 wymaga testów offline i przygotowania NUnit EditMode do zbiorczego odbioru.

## B-7801 · Odbiór toru z warsztatu · MiniGolfLayout

Porównaj kolejność paneli od startu do dołka z projektem po ID i orientacji. Wskaż pierwszy błąd i oczekiwany element. Zamiana sąsiadów, obrót i dodatkowy panel na końcu.

## B-7802 · Zapas łączników · MiniGolfJoints

Z par kolejnych profili wyjście–wejście odczytaj typ łącznika ze skierowanej tabeli. Odejmij zapas i wypisz niedobory według typu. Odwrotna para bez wpisu oznacza brak połączenia. Powtórzony typ zużywa kolejną sztukę.

## B-7803 · Skrzynia na bramkę · MiniGolfArch

Dobierz najlżejszą pustą skrzynię mieszczącą bramkę z luzem z każdej strony. Dopuść tylko obrót podstawy o ćwierć obrotu i zwróć orientację, preferując brak obrotu. Styk po obrocie i zbyt niskie wieko.

## B-7804 · Stos płyt toru · MiniGolfStack

Dla kolejności od dołu oblicz masę nad każdą płytą i wskaż wszystkie przekroczone limity. Przekładka między płytami obciąża tylko płyty poniżej. Jedna płyta, równość i przekroczenie samą przekładką.

## B-7805 · Rolki wykładziny · MiniGolfRolls

Przydziel pasy w kolejności zlecenia do rolki tej samej szerokości z najmniejszą wystarczającą resztą. Uwzględnij stratę na każde cięcie, bez łączenia. Zwróć przydział i braki. Pas mieszczący się bez straty, ale za długi po jej doliczeniu. Nieudana próba nie zużywa rolki.

## B-7806 · Dostęp do palet · MiniGolfLoad

W jednym rzędzie od drzwi policz dla kolejnych postojów obce palety wymagające czasowego wyjęcia przed najgłębszą dostawą. Odtwórz ich kolejność po każdym postoju. Wspólna przeszkoda dla kilku palet liczona raz na postój. Sprawdź nieznany cel.

## B-7807 · Wjazd przed zamknięciem placu · MiniGolfGate

Dla każdej bramy dolicz dojazd i znajdź najwcześniejszy pełny przejazd w oknie poza blokadami. Wybierz najwcześniejszy koniec, podaj czas oczekiwania. Nakładające się blokady i przejazd kończący się na początku blokady.

## B-7808 · Kursy z parkingu · MiniGolfShuttle

Podziel kolejkę palet na minimalną liczbę kolejnych kursów wózka bez zmiany kolejności przy limicie masy i miejsc. Zwróć skład kursów. Paleta ponad limit unieważnia cały plan. Sprawdź niezależne wyczerpanie miejsc.

## B-7809 · Które tory otworzą się na czas · MiniGolfOpening

Dla każdego toru wyznacz najpóźniejszy przyjazd wymaganych paczek i dodaj czas montażu. Zwróć gotowość względem otwarcia oraz brakujące ID. Paczka wspólna dla dwóch torów, brak skanu i gotowość dokładnie na czas.

## B-7810 · Awaryjny dowóz przeszkody · MiniGolfRescue

Spośród magazynów z właściwą rewizją przeszkody wybierz najtańszy dowóz mieszczący się w terminie po załadunku i jeździe. Przy równym koszcie preferuj wcześniejszy przyjazd. Tańszy spóźniony kurs, niezgodna rewizja i zerowy stan.

## B-7811 · Przerwa przy rozładunku · MiniGolfRain

Przesuń koniec rozładunku o czas przestojów w deszczu. Praca wznawia się bez utraty postępu. Zwróć koniec i sumę faktycznego postoju. Scal nakładające się opady. Opóźnienie może wprowadzić zmianę w kolejny opad. Deszcz od chwili zakończenia nic nie zmienia.

## B-7812 · Zwrot kijów do skrzyń · MiniGolfClubs

Przypisz zeskanowane kije do macierzystych skrzyń według numerów seryjnych. Wypisz braki, pomyłki skrzyń i obce numery. Pierwszy skan rozstrzyga. Powtórny skan w innej skrzyni zgłoś jako duplikat. Nie powiększaj liczby zwrotów.

## B-7813 · Uszkodzenia modułów po festynie · MiniGolfDamage

Porównaj zbiory ID wad przy wydaniu i zwrocie tego samego panelu. Wyceń jedynie nowe wady według typu do limitu odpowiedzialności panelu. Brak protokołu oznacza brak wyceny. Sprawdź usuniętą wadę, nieznaną stawkę i limit.

## B-7814 · Dopłata za przetrzymanie toru · MiniGolfRental

Po upływie terminu i karencji nalicz stawkę za każdy rozpoczęty okres do limitu umowy. Zwróć liczbę okresów i kwotę dla jednego zwrotu. Zwrot po północy, koniec karencji, pełny okres i minuta ponad okres. Odrzuć zerową długość okresu.

## B-7815 · Wybór bazy po ostatnim festynie · MiniGolfReturn

Wybierz bazę mieszczącą wszystkie zwrotne palety i pełny rozładunek w oknie. Minimalizuj opłatę wjazdową plus koszt paliwa z podanego zużycia w ml i ceny za litr. Zaokrąglij paliwo raz do grosza, połówki w górę. Sprawdź pół grosza, oczekiwanie przed otwarciem i najtańszą bazę bez miejsca.
