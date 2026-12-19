# S118 · Fala 123 · Turniej unihokeja na Podlasiu

Propozycja. Gracz kompletuje palety z kijami, piłkami, bramkami i bandami dla hal, planuje kurs przed meczami i rozlicza zwroty po turnieju. Każdy model przyjmuje pełne dane scenariusza niezależnie od innych kart. Podłączenie do gry wymaga osobnego odbioru.

Czysty C# w Game.Gameplay, typy pomocnicze zagnieżdżone. Jedyna zależność poza biblioteką standardową to game/Assets/_Project/Gameplay/CargoFit.cs do odczytu. Przed obliczeniem dla kursu paletowego wywołaj CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown i Incompatible zwróć werdykt bez wyniku. Nie zmieniaj wejścia. Rozróżnij błędne dane i niewykonalność. Sprawdź identyfikatory, odwołania, zakresy i przepełnienia. Zachowaj kolejność zdarzeń, pozostałe remisy rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i ciągłe całkowite minuty symulacji z oknami [od, do). Parametry fikcyjnego scenariusza z danych, przykłady WORKING_VALUE.

D102 przewiduje PLN, stałą cenę paliwa z ustawień, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedną firmę na profil i raport o północy symulacji. Bez zmian UI, skórek, ruchu AI, scen, świata, KTL, kierownic i zapisu gry. D107 przewiduje testy offline i zbiorczy odbiór Unity.

## B-9901 · Pary kijów jednej długości · FloorballStickPairs

Według długości w mm zestaw lewy i prawy kij. Podaj maksimum par i reszty każdej strony. Nie łącz kijów różnych długości nawet przy niedoborze jednej sztuki. Próba graniczna — Nieparzysta liczba kijów jednej strony przy parzystej drugiej.

## B-9902 · Twardość piłek · FloorballBallHardness

Dla każdej hali odfiltruj piłki o twardości w domkniętym zakresie z danych. Pokryj zapotrzebowanie hali sprawnymi sztukami i wypisz ID poza zakresem. Twardość równa granicy zakresu jest dopuszczalna. Próba graniczna — Piłka dokładnie na dolnej granicy pokrywa zapotrzebowanie.

## B-9903 · Siatki do bramek · FloorballGoalNets

Przydziel siatki o przedziałach dopuszczalnej szerokości do bramek rosnąco po szerokości. Wybieraj wolną pasującą z najniższym górnym limitem. Wypisz pary i braki. Próba graniczna — Szersza bramka wymaga jedynej uniwersalnej siatki.

## B-9904 · Cięcie band · FloorballBoardCuts

Z każdej palety desek po odjęciu uszkodzonych końców policz całe odcinki bandy o zadanej długości z rzazem tylko między odcinkami. Zwróć sumę i braki do zamówienia. Próba graniczna — Ostatni odcinek kończy się na krawędzi deski.

## B-9905 · Kaski na rozgrzewkę · FloorballHelmetPeak

Z rezerwacji grup oblicz szczyt równoczesnych wypożyczeń kasków dla każdego rozmiaru i dodatkowy zapas do dowozu ponad stan hali. Zwrot i wydanie w tej samej minucie księguj najpierw jako zwrot. Próba graniczna — Zwrot i wydanie w tej samej minucie.

## B-9906 · Łopatki w barwach drużyny · FloorballBladeLots

Każdej drużynie w kolejności zgłoszeń wydaj łopatki z jednej najmniejszej wystarczającej partii jej koloru. Zwróć numery partii i niedostarczone zamówienia. Próba graniczna — Nieudana rezerwacja pozostawia pełny stan kolejnej drużynie.

## B-9907 · Ochraniacze w gniazdach · FloorballPadSlots

Sprawdź podany przydział ochraniaczy do gniazd palety według grubości, długości i łącznej masy z tarą. Zwróć wszystkie naruszenia z ID. Próba graniczna — Każdy ochraniacz pasuje, ale tara powoduje przekroczenie limitu.

## B-9908 · Ławki do windy · FloorballBenchLift

Podziel kolejkę palet ze złożonymi ławkami na maksymalne kolejne partie do windy według masy i miejsc. Wskaż pierwszą niemożliwą paletę. Próba graniczna — Jedna paleta przekracza limit pustej windy.

## B-9909 · Wybór rampy hali · FloorballDockWindow

Dla przyjazdu i czasu obsługi znajdź najwcześniejszą wolną lukę w godzinach pracy każdej rampy po odjęciu rezerwacji. Zwróć najlepszą rampę i oczekiwanie albo odmowę. Styk z rezerwacją jest dozwolony. Próba graniczna — Obsługa kończy się dokładnie przy początku rezerwacji.

## B-9910 · Otwarcie boiska · FloorballRinkRelease

Dla każdego boiska wyznacz pierwszą minutę dostępności wszystkich wymaganych kategorii po odbiorach częściowych. Dla niegotowych wypisz braki. Próba graniczna — Ostatnia dostawa domyka dwie kategorie jednocześnie.

## B-9911 · Dostęp do palet od tyłu · FloorballRearAccess

Dla niezależnych rzędów od drzwi i kolejności hal wskaż na każdym postoju palety, które trzeba chwilowo wyjąć, by dostać się do dostawy. Usuń dostarczone, odtwórz kolejność reszty. Wspólną przeszkodę licz raz na postój. Próba graniczna — Dwie dostawy na jednym postoju dzielą tę samą paletę zasłaniającą.

## B-9912 · Czy zdążę po zapasowe piłki · FloorballSpareBalls

Porównaj warianty objazdu przez magazyny mające żądaną twardość piłek. Uwzględnij oba odcinki, otwarcie i czas wydania. Spośród powrotów do terminu wybierz najkrótszy dystans, potem najwcześniejszy powrót. Odróżnij brak zapasu od spóźnienia. Próba graniczna — Magazyn z zapasem otwiera się za późno na powrót.

## B-9913 · Gdzie zostały piloty tablic · FloorballRemoteCustody

Odtwórz położenie każdego pilota z manifestu początkowego i przekazań między autem, halami i bazą. Przy niezgodnym nadawcy zwróć indeks pierwszego błędu i ostatni poprawny stan. Rozstrzygaj zdarzenia w tej samej minucie kolejnością wejścia. Próba graniczna — Przekazanie od hali, która nie miała pilota.

## B-9914 · Kaucje za kije · FloorballStickBond

Dla wydanych kijów i zwrotów do chwili rozliczenia policz zwolnioną i zatrzymaną kaucję według kwot z manifestu. Zwrot w chwili rozliczenia uwzględnij, ponowny zwrot odrzuć. Sprawdź zachowanie sumy. Potrącenie ogranicz do kaucji. Próba graniczna — Koszt uszkodzenia przewyższa kaucję jednego kija.

## B-9915 · Kursy na przełomie dnia · FloorballNightLedger

Pogrupuj opłacone kursy turnieju według hali i doby płatności. Zwróć liczbę kursów, przychód, koszty przypisane do tych kursów i saldo. Pomiń nieopłacone. Płatność dokładnie o północy trafia do kolejnej doby. Próba graniczna — Płatność dokładnie o północy należy do kolejnej doby.
