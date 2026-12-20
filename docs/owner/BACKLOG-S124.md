# S124 · Fala 129 · Turniej judo na Podlasiu

Propozycja. Gracz kompletuje palety z matami tatami, kompletami judogi, pasami, wagami kontrolnymi, zegarami sędziowskimi i podkładami amortyzującymi dla hal sportowych na Podlasiu, planuje kurs przed zawodami i rozlicza zwroty oraz kaucje na przełomie doby. Każdy model przyjmuje pełne dane scenariusza niezależnie od innych kart. Podłączenie do gry wymaga osobnego odbioru.

Czysty C# w `Game.Gameplay`, typy pomocnicze zagnieżdżone. Jedyna zależność poza biblioteką standardową to `game/Assets/_Project/Gameplay/CargoFit.cs` (tylko odczyt). Przed obliczeniem dla kursu paletowego wywołaj `CargoFit.Check(CargoFit.Feature.Pallets, declared)`. Przy `Unknown` lub `Incompatible` zwróć werdykt bez wyniku. Nie zmieniaj wejścia. Rozróżnij błędne dane i niewykonalność. Sprawdź identyfikatory, odwołania, zakresy i przepełnienia. Zachowaj kolejność zdarzeń, pozostałe remisy rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i ciągłe całkowite minuty symulacji z oknami `[od, do)`. Parametry fikcyjnego scenariusza z danych, przykłady `WORKING_VALUE`.

D102 przewiduje PLN (w groszach), stałą cenę paliwa z pliku ustawień (dane, nie kod), nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedną firmę na profil gracza i raport dnia rozliczany o północy czasu symulacji (płatność dokładnie o północy trafia do kolejnej doby). D103 dotyczy ruchu AI wyłącznie na osobnych scenach testowych — poza zakresem tej fali. D104 (KTL), D105 (skórki UI), D106 (migracja na HDD) i kierownice są poza zakresem tej fali. Bez zmian UI, skórek, ruchu AI, scen, świata, KTL, kierownic, zapisu gry i migracji. D107 przewiduje kompilację i testy offline (.NET SDK / Roslyn) teraz oraz zbiorczy odbiór EditMode w Unity po scaleniu fali.

## B-10501 · Maty tatami według grubości i gęstości · JudoTatamiDensity

Dla każdego pola walki odfiltruj sprawne maty tatami o grubości w mm i gęstości w kg/m³ mieszczących się w domkniętych przedziałach `[min, max]` z danych. Pokryj zapotrzebowanie sprawnymi sztukami i wypisz ID odrzucone jako uszkodzone lub poza zakresem. Wartość równa granicy jest dopuszczalna. Próba graniczna — Mata dokładnie na górnej granicy gęstości pokrywa zapotrzebowanie.

## B-10502 · Komplety judogi według rozmiaru i koloru · JudoJudogiPairs

Według rozmiaru i koloru (np. biały, niebieski) zestaw bluzę ze spodniami judogi. Podaj maksimum pełnych kompletów oraz reszty każdej części. Nie łącz różnych rozmiarów ani kolorów nawet przy niedoborze jednej sztuki. Próba graniczna — Równy rozmiar, ale niezgodny kolor bluzy i spodni.

## B-10503 · Cięcie taśm łączących krawędzie mat · JudoBorderStripCut

Z każdej rolki taśmy po odjęciu uszkodzonych końców w mm policz pełne pasy o zadanej długości z rzazem tylko między pasami. Zwróć sumę pasów, resztki i braki do zamówienia. Próba graniczna — Ostatni pas kończy się dokładnie na krawędzi rolki.

## B-10504 · Pasy turniejowe w partiach · JudoBeltLotOrder

Każdemu klubowi w kolejności zgłoszeń wydaj pasy wymaganego koloru i długości z jednej najmniejszej wystarczającej partii. Zwróć numery partii i niespełnione zgłoszenia. Próba graniczna — Nieudany przydział pozostawia pełny stan partii kolejnemu klubowi.

## B-10505 · Wagi kontrolne według zakresu masy · JudoScaleSpan

Przydziel wagi kontrolne o domkniętych przedziałach dopuszczalnego obciążenia w g do kategorii wagowych rosnąco po wymaganym maksimum masy. Wybieraj wolną pasującą wagę z najniższym górnym limitem (remis po ID ordinal). Wypisz pary i braki. Próba graniczna — Najcięższa kategoria wymaga jedynej wagi uniwersalnej.

## B-10506 · Plastrony z numerami na rozgrzewkę · JudoBibPeak

Z rezerwacji sesji rozgrzewki oblicz szczyt równoczesnych wypożyczeń plastronów startowych dla każdego koloru oraz dodatkowy zapas do dowozu ponad stan hali. Zwrot i wydanie w tej samej minucie księguj najpierw jako zwrot. Próba graniczna — Zwrot i wydanie w tej samej minucie.

## B-10507 · Podkłady amortyzujące w gniazdach · JudoPadCrateSlots

Sprawdź podany przydział podkładów i klinów piankowych do gniazd palety według długości, grubości w mm i łącznej masy z tarą w g. Zwróć wszystkie naruszenia z ID. Próba graniczna — Każdy element pasuje wymiarami, ale tara powoduje przekroczenie limitu masy.

## B-10508 · Palety mat do windy towarowej · JudoMatLift

Podziel kolejkę palet z matami tatami na maksymalne kolejne partie do windy według masy w g i liczby miejsc. Wskaż pierwszą niemożliwą paletę. Próba graniczna — Pojedyncza paleta przekracza limit pustej windy.

## B-10509 · Wybór rampy hali sportowej · JudoHallDock

Dla przyjazdu i czasu obsługi znajdź najwcześniejszą wolną lukę w godzinach pracy każdej rampy po odjęciu rezerwacji. Zwróć najlepszą rampę i czas oczekiwania albo odmowę. Styk z rezerwacją jest dozwolony. Próba graniczna — Obsługa kończy się dokładnie przy początku rezerwacji.

## B-10510 · Otwarcie pola walki tatami · JudoMatAreaRelease

Dla każdego pola walki wyznacz pierwszą minutę dostępności wszystkich wymaganych kategorii sprzętu po odbiorach częściowych. Dla niegotowych wypisz braki. Próba graniczna — Ostatnia dostawa domyka dwie kategorie jednocześnie.

## B-10511 · Dostęp do palet od drzwi naczepy · JudoRearUnload

Dla niezależnych rzędów od drzwi naczepy i kolejności hal wskaż na każdym postoju palety, które trzeba chwilowo wyjąć, by dostać się do dostawy. Usuń dostarczone i odtwórz kolejność reszty. Wspólną przeszkodę licz raz na postój. Próba graniczna — Dwie dostawy na jednym postoju dzielą tę samą paletę zasłaniającą.

## B-10512 · Objazd po zapasowe pasy i taśmy · JudoSpareBelts

Porównaj warianty objazdu przez magazyny mające wymagany kod pasa lub taśmy. Uwzględnij oba odcinki, godziny otwarcia i czas wydania. Spośród powrotów do terminu wybierz najkrótszy dystans, potem najwcześniejszy powrót. Odróżnij brak zapasu od spóźnienia. Próba graniczna — Magazyn z zapasem otwiera się za późno na powrót.

## B-10513 · Gdzie zostały zegary sędziowskie · JudoTimerCustody

Odtwórz położenie każdego zegara sędziowskiego i tablicy kar z manifestu początkowego i przekazań między autem, halami i bazą. Przy niezgodnym nadawcy zwróć indeks pierwszego błędu i ostatni poprawny stan. Zdarzenia w tej samej minucie rozstrzygaj kolejnością wejścia. Próba graniczna — Przekazanie z hali, która nie miała zegara.

## B-10514 · Kaucje za zapasowe judogi klubowe · JudoKimonoBond

Dla wydanych kompletów judogi i zwrotów do chwili rozliczenia policz zwolnioną i zatrzymaną kaucję według kwot w groszach z manifestu. Zwrot dokładnie w chwili rozliczenia uwzględnij, ponowny zwrot odrzuć. Sprawdź zachowanie sumy. Potrącenie ogranicz do kaucji. Próba graniczna — Koszt naprawy lub czyszczenia przewyższa kaucję jednego kompletu.

## B-10515 · Kursy turnieju na przełomie doby · JudoMidnightLedger

Pogrupuj opłacone kursy turnieju według hali i doby płatności (PLN w groszach, stała cena paliwa z danych ustawień wg D102). Zwróć liczbę kursów, przychód, koszty przypisane do tych kursów i saldo. Pomiń nieopłacone. Płatność dokładnie o północy symulacji trafia do kolejnej doby. Próba graniczna — Płatność dokładnie o północy należy do kolejnej doby.
