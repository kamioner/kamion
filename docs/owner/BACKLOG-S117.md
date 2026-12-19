# S117 · Fala 122 · Turniej siatkówki na Podlasiu

Propozycja. Gracz kompletuje palety z siatkami, słupkami i piłkami dla hal, planuje kurs przed meczami i rozlicza zwroty po turnieju. Każdy model przyjmuje pełne dane scenariusza niezależnie od innych kart. Podłączenie do gry wymaga osobnego odbioru.

Czysty C# w Game.Gameplay, typy pomocnicze zagnieżdżone. Jedyna zależność poza biblioteką standardową to game/Assets/_Project/Gameplay/CargoFit.cs do odczytu. Przed obliczeniem dla kursu paletowego wywołaj CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown i Incompatible zwróć werdykt bez wyniku. Nie zmieniaj wejścia. Rozróżnij błędne dane i niewykonalność. Sprawdź identyfikatory, odwołania, zakresy i przepełnienia. Zachowaj kolejność zdarzeń, pozostałe remisy rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i ciągłe całkowite minuty symulacji z oknami [od, do). Parametry fikcyjnego scenariusza z danych, przykłady WORKING_VALUE.

D102 przewiduje PLN, stałą cenę paliwa z ustawień, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedną firmę na profil i raport o północy symulacji. Bez zmian UI, skórek, ruchu AI, scen, świata, KTL, kierownic i zapisu gry. D107 przewiduje testy offline i zbiorczy odbiór Unity.

## B-9801 · Komplety siatek z antenkami · VolleyballNetKits

Zlicz sprawne siatki według klasy szerokości oraz antenki. Na kort jednej klasy wydaj jedną siatkę tej klasy i dwie antenki. Zwróć pełne komplety, luźne sztuki i braki. Nie łącz siatki z antenkami przy niedoborze jednej sztuki.

## B-9802 · Słupki do tulei · VolleyballPostSleeves

Według klasy wysokości zestaw lewy i prawy słupek oraz dwie tuleje podłogowe na kort. Podaj maksimum kompletów i reszty. Nie łącz słupków różnych klas nawet przy niedoborze jednej sztuki.

## B-9803 · Ciśnienie piłek · VolleyballBallPressure

Dla każdej hali odfiltruj piłki o ciśnieniu w domkniętym zakresie z danych. Pokryj zapotrzebowanie hali sprawnymi sztukami i wypisz ID poza zakresem. Ciśnienie równe granicy zakresu jest dopuszczalne.

## B-9804 · Taśma na antenki · VolleyballAntennaTape

Każdej parze antenek w kolejności kortów wydaj najmniejszą wystarczającą wolną rolkę taśmy wymaganego koloru. Zwróć pary ID i korty bez taśmy. Długość równa zapotrzebowaniu pasuje.

## B-9805 · Stanowiska sędziowskie · VolleyballRefereeStand

Przydziel hali wolne stanowisko o wysokości platformy nie mniejszej niż wymagana. Wybierz najmniejszą wystarczającą wysokość, potem ID. Wypisz hale bez stanowiska. Wysokość równa wymaganiu pasuje.

## B-9806 · Tablice wyników · VolleyballScoreFlip

Przydziel hali wolną tablicę o wysokości cyfry nie mniejszej niż wymagana. Wybierz najmniejszą wystarczającą wysokość, potem ID. Wypisz hale bez tablicy. Wysokość równa wymaganiu pasuje.

## B-9807 · Taśma na linie kortu · VolleyballLineTape

Z każdej rolki po odjęciu uszkodzonych końców policz całe obwody kortu z rzazem tylko między obwodami. Zwróć sumę i braki do zamówienia. Ostatni obwód może kończyć się na krawędzi rolki.

## B-9808 · Wybór rampy hali · VolleyballDockWindow

Dla przyjazdu i czasu obsługi znajdź najwcześniejszą wolną lukę w godzinach pracy każdej rampy po odjęciu rezerwacji. Zwróć najlepszą rampę i oczekiwanie albo odmowę. Styk z rezerwacją jest dozwolony.

## B-9809 · Otwarcie kortu · VolleyballCourtOpen

Dla każdego kortu wyznacz pierwszą minutę dostępności wszystkich wymaganych kategorii po odbiorach częściowych. Dla niegotowych wypisz braki. Ostatnia dostawa może domknąć dwie kategorie jednocześnie.

## B-9810 · Dostęp do palet od tyłu · VolleyballRearAccess

Dla niezależnych rzędów od drzwi i kolejności hal wskaż na każdym postoju palety, które trzeba chwilowo wyjąć, by dostać się do dostawy. Usuń dostarczone, odtwórz kolejność reszty. Wspólną przeszkodę licz raz na postój.

## B-9811 · Czy zdążę po zapasowe piłki · VolleyballSpareBalls

Porównaj warianty objazdu przez magazyny mające żądaną klasę piłek. Uwzględnij oba odcinki, otwarcie i czas wydania. Spośród powrotów do terminu wybierz najkrótszy dystans, potem najwcześniejszy powrót. Odróżnij brak zapasu od spóźnienia.

## B-9812 · Gdzie zostały gwizdki · VolleyballWhistleCustody

Odtwórz położenie każdego gwizdka z manifestu początkowego i przekazań między autem, halami i bazą. Przy niezgodnym nadawcy zwróć indeks pierwszego błędu i ostatni poprawny stan. Rozstrzygaj zdarzenia w tej samej minucie kolejnością wejścia.

## B-9813 · Odbiór uszkodzonych piłek · VolleyballBallRepair

Podziel zwroty na partie według warsztatu i rodzaju usterki, w obrębie grupy według czasu zgłoszenia i ID. Zamykaj partię po osiągnięciu limitu sztuk. Zwróć pełne partie i resztę. Wielokrotność limitu nie tworzy pustej partii.

## B-9814 · Kaucje za siatki · VolleyballNetBond

Dla wydanych siatek i zwrotów do chwili rozliczenia policz zwolnioną i zatrzymaną kaucję według kwot z manifestu. Zwrot w chwili rozliczenia uwzględnij, ponowny zwrot odrzuć. Sprawdź zachowanie sumy. Potrącenie ogranicz do kaucji.

## B-9815 · Kursy na przełomie dnia · VolleyballNightLedger

Pogrupuj opłacone kursy turnieju według hali i doby płatności. Zwróć liczbę kursów, przychód, koszty przypisane do tych kursów i saldo. Pomiń nieopłacone. Płatność dokładnie o północy trafia do kolejnej doby.
