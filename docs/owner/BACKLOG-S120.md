# S120 · Fala 125 · Turniej piłki ręcznej na Podlasiu

Propozycja. Gracz kompletuje palety ze sprzętem meczowym (stroje, piłki, osłony słupków, taśmy, żywica, narzutki, tablice, wózki) dla hal na Podlasiu, planuje okna rozładunku i objazdy oraz rozlicza kaucje i kursy na przełomie doby. Każdy model przyjmuje pełne dane scenariusza niezależnie od innych kart. Podłączenie do gry wymaga osobnego odbioru.

Czysty C# w `Game.Gameplay`, typy pomocnicze zagnieżdżone. Jedyna zależność poza biblioteką standardową to `game/Assets/_Project/Gameplay/CargoFit.cs` do odczytu. Przed obliczeniem dla kursu paletowego wywołaj `CargoFit.Check(CargoFit.Feature.Pallets, declared)`. Przy `Unknown` lub `Incompatible` zwróć werdykt bez wyniku. Nie zmieniaj wejścia. Rozróżnij błędne dane i niewykonalność. Sprawdź identyfikatory, odwołania, zakresy i przepełnienia. Zachowaj kolejność zdarzeń, pozostałe remisy rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i ciągłe całkowite minuty symulacji z oknami `[od, do)`. Parametry fikcyjnego scenariusza z danych, przykłady `WORKING_VALUE`.

D102 przewiduje PLN (w groszach), stałą cenę paliwa z pliku ustawień, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedną firmę na profil i raport dnia rozliczany o północy symulacji. Bez zmian UI, skórek, ruchu AI, scen, świata, KTL, kierownic i zapisu gry. D107 przewiduje testy offline (.NET SDK / Roslyn) i zbiorczy odbiór Unity.

## B-10101 · Komplety koszulek i getrów · HandballJerseyMatch

Według rozmiaru i koloru drużyny zestaw koszulkę z getrami. Podaj maksimum pełnych kompletów oraz reszty każdego elementu. Nie łącz różnych rozmiarów ani barw nawet przy braku jednej sztuki. Próba graniczna — nieparzysta liczba koszulek przy parzystej liczbie getrów tego samego rozmiaru i koloru.

## B-10102 · Obwód piłek · HandballBallSize

Dla każdej kategorii wiekowej odfiltruj piłki o obwodzie w mm w domkniętym zakresie `[min, max]` z danych. Pokryj zapotrzebowanie sprawnymi sztukami i wypisz ID odrzucone jako poza zakresem lub uszkodzone. Obwód równy granicy zakresu jest dopuszczalny. Próba graniczna — piłka dokładnie na górnej granicy obwodu pokrywa zapotrzebowanie.

## B-10103 · Osłony słupków bramek · HandballPostGuards

Przydziel osłony słupków o przedziałach dopuszczalnej wysokości `[min, max]` do bramek rosnąco po wysokości słupka. Wybieraj wolną pasującą osłonę z najniższym górnym limitem (remis po ID ordinal). Wypisz pary i braki. Próba graniczna — najwyższy słupek wymaga jedynej uniwersalnej osłony.

## B-10104 · Cięcie taśmy linii boiska · HandballTapeCuts

Z każdej rolki taśmy po odjęciu uszkodzonego początku i końca policz całe odcinki linii o zadanej długości z naddatkiem cięcia tylko między odcinkami. Zwróć sumę odcinków i braki do zamówienia. Próba graniczna — ostatni odcinek kończy się dokładnie na krawędzi użytecznego odcinka rolki.

## B-10105 · Pojemniki z żywicą na rozgrzewkę · HandballResinPeak

Z rezerwacji drużyn na przedziały `[od, do)` oblicz szczyt równoczesnego zapotrzebowania na pojemniki z żywicą każdego typu i dodatkowy zapas do dowozu ponad stan hali. Zwrot i wydanie w tej samej minucie księguj najpierw jako zwrot. Próba graniczna — zwrot i wydanie w tej samej minucie.

## B-10106 · Narzutki bramkarskie według partii · HandballBibLots

Każdej drużynie w kolejności zgłoszeń wydaj wymaganą liczbę narzutek z jednej najmniejszej wystarczającej partii jej koloru (remis po ID partii ordinal). Zwróć numery partii i niedostarczone zgłoszenia. Próba graniczna — nieudana rezerwacja pozostawia pełny stan kolejnej drużynie.

## B-10107 · Tablice taktyczne w gniazdach · HandballBoardSlots

Sprawdź podany przydział tablic taktycznych do gniazd skrzyni paletowej według szerokości, wysokości i łącznej masy z tarą skrzyni. Zwróć wszystkie naruszenia z ID (nie przerywaj na pierwszym). Próba graniczna — każda tablica pasuje wymiarami i masą, ale tara powoduje przekroczenie limitu.

## B-10108 · Wózki z piłkami do windy · HandballCartLift

Podziel kolejkę wózków z piłkami na maksymalne kolejne partie do windy według limitu masy i liczby miejsc. Zachowaj kolejność kolejki i wskaż pierwszą niemożliwą pozycję. Próba graniczna — pojedynczy wózek przekracza limit pustej windy.

## B-10109 · Wybór zatoki rozładunkowej · HandballDockWindow

Dla przyjazdu i czasu obsługi znajdź najwcześniejszą wolną lukę w godzinach pracy każdej zatoki po odjęciu rezerwacji `[od, do)`. Zwróć najlepszą zatokę (najkrótsze oczekiwanie, remis po ID ordinal) i oczekiwanie albo odmowę. Styk z rezerwacją jest dozwolony. Próba graniczna — obsługa kończy się dokładnie przy początku rezerwacji.

## B-10110 · Otwarcie boiska meczowego · HandballCourtRelease

Dla każdego boiska wyznacz pierwszą minutę dostępności wszystkich wymaganych kategorii sprzętu po odbiorach częściowych. Dla niegotowych wypisz brakujące kategorie. Próba graniczna — ostatnia dostawa domyka dwie kategorie jednocześnie.

## B-10111 · Dostęp do palet od tyłu · HandballRearUnload

Dla niezależnych rzędów liczonych od drzwi i kolejności hal wskaż na każdym postoju palety, które trzeba chwilowo wyjąć, by dostać się do dostawy. Usuń dostarczone, odtwórz kolejność reszty. Wspólną przeszkodę licz raz na postój. Próba graniczna — dwie dostawy na jednym postoju dzielą tę samą paletę zasłaniającą.

## B-10112 · Objazd po zapasowe piłki · HandballSpareBalls

Porównaj warianty objazdu przez magazyny mające wymagany zapas sprawnych piłek żądanego obwodu. Uwzględnij oba odcinki, okno otwarcia i czas wydania. Spośród powrotów do terminu wybierz najkrótszy dystans, potem najwcześniejszy powrót (remis po ID ordinal). Odróżnij brak zapasu od spóźnienia. Próba graniczna — magazyn z zapasem otwiera się za późno na terminowy powrót.

## B-10113 · Piecza nad stoperami sędziowskimi · HandballTimerCustody

Odtwórz położenie każdego stopera z manifestu początkowego i listy przekazań między autem, halami i bazą. Przy niezgodnym nadawcy lub nieznanym ID zwróć indeks pierwszego błędu i ostatni poprawny stan. Zdarzenia w tej samej minucie rozstrzygaj kolejnością wejścia. Próba graniczna — przekazanie od hali, która nie posiada stopera.

## B-10114 · Kaucje za komplety bramkarskie · HandballGoalieBond

Dla wydanych kompletów bramkarskich i zwrotów do chwili rozliczenia (włącznie) policz zwolnioną i zatrzymaną kaucję według kwot z manifestu. Ponowny zwrot odrzuć, potrącenie ogranicz do kaucji danego kompletu i sprawdź zachowanie sumy. Próba graniczna — koszt uszkodzenia przewyższa kaucję jednego kompletu.

## B-10115 · Raport dobowy turnieju · HandballMidnightLedger

Pogrupuj opłacone kursy turnieju według hali i doby płatności (D102: raport o północy symulacji, PLN w groszach, stała cena paliwa z ustawień). Zwróć liczbę kursów, przychód, koszty przypisane do tych kursów i saldo. Pomiń nieopłacone. Płatność dokładnie o północy trafia do kolejnej doby. Próba graniczna — płatność dokładnie o północy należy do kolejnej doby.
