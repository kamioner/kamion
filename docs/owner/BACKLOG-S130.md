# S130 · Fala 127 · Turniej darta na Podlasiu

Propozycja. Gracz kompletuje palety z lotkami, grotami, shaftami, matami ochronnymi oche, tarczami sizalowymi, oświetleniem pierścieniowym i stojakami dla stanowisk turnieju darta, planuje kurs przed zawodami i rozlicza zwroty po turnieju. Każdy model przyjmuje pełne dane scenariusza niezależnie od innych kart. Podłączenie do gry wymaga osobnego odbioru.

Czysty C# w Game.Gameplay, typy pomocnicze zagnieżdżone. Jedyna zależność poza biblioteką standardową to game/Assets/_Project/Gameplay/CargoFit.cs do odczytu. Przed obliczeniem dla kursu paletowego wywołaj CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown i Incompatible zwróć werdykt bez wyniku. Nie zmieniaj wejścia. Rozróżnij błędne dane i niewykonalność. Sprawdź identyfikatory, odwołania, zakresy i przepełnienia. Zachowaj kolejność zdarzeń, pozostałe remisy rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i ciągłe całkowite minuty symulacji z oknami [od, do). Parametry fikcyjnego scenariusza z danych, przykłady WORKING_VALUE.

D102 przewiduje PLN, stałą cenę paliwa z ustawień, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedną firmę na profil i raport o północy symulacji. Bez zmian UI, skórek, ruchu AI, scen, świata, KTL, kierownic i zapisu gry. D107 przewiduje testy offline i zbiorczy odbiór Unity.

## B-11101 · Lotki według masy barelu · DartsBarrelWeight

Dla każdego zawodnika odfiltruj sprawne zestawy lotek o wymaganym typie gwintu i masie barelu w g mieszczącej się w domkniętym przedziale [min, max] z danych. Pokryj zapotrzebowanie sprawnymi kompletami i wypisz ID odrzucone jako uszkodzone, błędnego gwintu lub poza zakresem. Masa równa granicy jest dopuszczalna. Próba graniczna — Zestaw dokładnie na górnej granicy masy pokrywa zapotrzebowanie.

## B-11102 · Pary grotów i shaftów · DartsTipShaftPairs

Według rodzaju gwintu i długości w mm zestaw pasujące groty z shaftami z danych. Podaj maksimum kompletnych par i reszty każdego rodzaju. Nie łącz elementów różnych gwintów ani klas długości nawet przy niedoborze jednej sztuki. Próba graniczna — Równy gwint, ale niezgodna klasa długości.

## B-11103 · Cięcie mat ochronnych · DartsOcheMatCuts

Z każdej rolki wykładziny na matę oche po odjęciu uszkodzonych końców policz pełne pasy o zadanej szerokości w mm z rzazem cięcia tylko między pasami. Zwróć sumę pasów, odpad końcowy każdej rolki i braki do zamówienia. Próba graniczna — Ostatni pas kończy się dokładnie na krawędzi rolki.

## B-11104 · Tarcze sizalowe w seriach · DartsBoardLotOrder

Każdemu stanowisku w kolejności zgłoszeń wydaj tarcze sizalowe z jednej najmniejszej wystarczającej partii wymaganego typu drutu i serii turniejowej. Zwróć numery partii i niespełnione zgłoszenia. Próba graniczna — Nieudany przydział pozostawia pełny stan partii kolejnemu stanowisku.

## B-11105 · Pierścienie oświetleniowe · DartsRingLightSpan

Przydziel regulowane pierścienie oświetleniowe o domkniętych przedziałach dopuszczalnej średnicy tarczy w mm do tarcz rosnąco po średnicy. Wybieraj wolny pasujący pierścień z najniższym górnym limitem. Wypisz pary i braki. Próba graniczna — Większa tarcza wymaga jedynego uniwersalnego pierścienia.

## B-11106 · Tabliczki wyników w szczycie · DartsMarkerBoardPeak

Z rezerwacji serii turniejowych oblicz szczyt równoczesnych użyć tabliczek wyników dla każdego rozmiaru oraz dodatkowy zapas do dowozu ponad stan sali. Zwrot i wydanie w tej samej minucie księguj najpierw jako zwrot. Próba graniczna — Zwrot i wydanie w tej samej minucie.

## B-11107 · Kasety na rzutki w gniazdach · DartsCaseSlotPack

Sprawdź podany przydział kaset z rzutkami i akcesoriami do gniazd palety według długości, grubości i łącznej masy z tarą w g. Zwróć wszystkie naruszenia z ID. Próba graniczna — Każda kaseta pasuje wymiarami, ale tara powoduje przekroczenie limitu masy.

## B-11108 · Stojaki tarcz do windy · DartsStandLiftBatches

Podziel kolejkę palet ze złożonymi stojakami tarcz na maksymalne kolejne partie do windy towarowej według masy i liczby miejsc. Zachowaj kolejność kolejki i wskaż pierwszą niemożliwą paletę. Próba graniczna — Pojedyncza paleta przekracza limit pustej windy.

## B-11109 · Wybór rampy sali · DartsVenueDockSlot

Dla chwili przyjazdu i czasu obsługi w minutach znajdź najwcześniejszą wolną lukę w godzinach pracy każdej rampy po odjęciu rezerwacji. Zwróć najlepszą rampę i czas oczekiwania albo odmowę. Styk z rezerwacją jest dozwolony. Próba graniczna — Obsługa kończy się dokładnie przy początku rezerwacji.

## B-11110 · Otwarcie stanowiska rzutu · DartsLaneRelease

Dla każdego stanowiska rzutu wyznacz pierwszą minutę dostępności wszystkich wymaganych kategorii sprzętu po odbiorach częściowych. Dla niegotowych stanowisk wypisz brakujące kategorie i ilości. Próba graniczna — Ostatnia dostawa domyka dwie kategorie jednocześnie.

## B-11111 · Dostęp do palet od tyłu · DartsRearUnload

Dla niezależnych rzędów liczonych od drzwi naczepy i kolejności sal wskaż na każdym postoju palety, które trzeba chwilowo wyjąć, by dostać się do dostawy. Usuń dostarczone i odtwórz kolejność reszty. Wspólną przeszkodę licz raz na postój. Próba graniczna — Dwie dostawy na jednym postoju dzielą tę samą paletę zasłaniającą.

## B-11112 · Objazd po zapasowe tarcze · DartsSpareBoards

Porównaj warianty objazdu przez magazyny mające wymaganą serię tarcz sizalowych. Uwzględnij oba odcinki trasy, godziny otwarcia i czas wydania. Spośród powrotów do terminu wybierz najkrótszy dystans, potem najwcześniejszy powrót. Odróżnij brak zapasu od spóźnienia. Próba graniczna — Magazyn z zapasem otwiera się za późno na powrót.

## B-11113 · Piecza nad tablicami LED · DartsScoreLedCustody

Odtwórz położenie każdej elektronicznej tablicy wyników LED z manifestu początkowego i przekazań między autem, stanowiskami i bazą. Przy niezgodnym nadawcy zwróć indeks pierwszego błędu i ostatni poprawny stan. Zdarzenia w tej samej minucie rozstrzygaj kolejnością wejścia. Próba graniczna — Przekazanie ze stanowiska, które nie miało tablicy.

## B-11114 · Kaucje za tarcze treningowe · DartsBoardBond

Dla wydanych tarcz treningowych i zwrotów do chwili rozliczenia policz zwolnioną i zatrzymaną kaucję według kwot w groszach z manifestu. Zwrot dokładnie w chwili rozliczenia uwzględnij, ponowny zwrot odrzuć. Sprawdź zachowanie sumy. Potrącenie ogranicz do kaucji. Próba graniczna — Koszt uszkodzenia przewyższa kaucję jednej tarczy.

## B-11115 · Kursy na przełomie doby · DartsMidnightLedger

Pogrupuj opłacone kursy turnieju darta według sali i doby płatności. Zwróć liczbę kursów, przychód, koszty przypisane do tych kursów (w tym stały koszt paliwa z ustawień) i saldo w groszach PLN. Pomiń nieopłacone. Płatność dokładnie o północy trafia do kolejnej doby. Próba graniczna — Płatność dokładnie o północy należy do kolejnej doby.
