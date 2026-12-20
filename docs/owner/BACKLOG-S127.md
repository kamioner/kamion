# S127 · Fala 132 · Zawody w wędkarstwie podlodowym na Podlasiu

Propozycja. Gracz kompletuje palety ze świdrami, wędkami, namiotami, przynętami, butami i skrzynkami dla stanowisk na lodzie, planuje kurs przed świtem i rozlicza kaucje po zawodach. Każdy model przyjmuje pełne dane scenariusza niezależnie od innych kart. Podłączenie do gry wymaga osobnego odbioru.

Czysty C# w Game.Gameplay, typy pomocnicze zagnieżdżone. Jedyna zależność poza biblioteką standardową to game/Assets/_Project/Gameplay/CargoFit.cs do odczytu. Przed obliczeniem dla kursu paletowego wywołaj CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown i Incompatible zwróć werdykt bez wyniku. Nie zmieniaj wejścia. Rozróżnij błędne dane i niewykonalność. Sprawdź identyfikatory, odwołania, zakresy i przepełnienia. Zachowaj kolejność zdarzeń, pozostałe remisy rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i ciągłe całkowite minuty symulacji z oknami [od, do). Parametry fikcyjnego scenariusza z danych, przykłady WORKING_VALUE.

D102 przewiduje PLN, stałą cenę paliwa z ustawień, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedną firmę na profil i raport o północy symulacji. Bez zmian UI, skórek, ruchu AI, scen, świata, KTL, kierownic i zapisu gry. D107 przewiduje testy offline i zbiorczy odbiór Unity.

## B-10801 · Świdry według średnicy otworu · IcefishAugerMatch

Dla każdego stanowiska odfiltruj sprawne świdry o średnicy ostrza w mm mieszczącej się w domkniętym przedziale [min, max] z danych i wymaganym typie ostrza. Pokryj zapotrzebowanie stanowiska sprawnymi sztukami i wypisz ID odrzucone jako uszkodzone, niezgodnego typu lub poza zakresem. Średnica równa granicy jest dopuszczalna. Próba graniczna — Świder dokładnie na górnej granicy średnicy pokrywa zapotrzebowanie.

## B-10802 · Wędki i kołowrotki według mocowania · IcefishRodPairs

Według typu mocowania i klasy długości wędki w mm zestaw pasujące wędki z kołowrotkami. Podaj maksimum kompletów i reszty każdego rodzaju. Nie łącz wędek i kołowrotków różnych mocowań ani klas długości nawet przy niedoborze jednej sztuki. Próba graniczna — Zgodne mocowanie, ale niezgodna klasa długości.

## B-10803 · Cięcie płacht namiotu lodowego · IcefishShelterCut

Z każdej beli płachty w mm po odjęciu uszkodzonych końców policz pełne poszycia na namioty o zadanej szerokości z naddatkiem cięcia tylko między poszyciami. Zwróć sumę pełnych poszyć i braki do zamówienia. Próba graniczna — Ostatnie poszycie kończy się dokładnie na krawędzi beli.

## B-10804 · Przynęty w partiach · IcefishBaitLotOrder

Każdemu stanowisku w kolejności zgłoszeń wydaj przynęty z jednej najmniejszej wystarczającej partii wymaganego rodzaju i kalibru w mm. Zwróć numery partii i niespełnione zgłoszenia. Próba graniczna — Nieudany przydział pozostawia pełny stan partii kolejnemu stanowisku.

## B-10805 · Buty lodowe według rozmiaru · IcefishBootSpan

Przydziel buty o domkniętych przedziałach rozmiaru w mm do uczestników rosnąco po wymaganym rozmiarze. Wybieraj wolną pasującą parę z najniższym górnym limitem. Wypisz pary i braki. Próba graniczna — Większy rozmiar wymaga jedynej uniwersalnej pary.

## B-10806 · Grzałki namiotów na świt · IcefishHeaterPeak

Z rezerwacji stanowisk oblicz szczyt równoczesnych wypożyczeń grzałek dla każdego typu paliwa oraz dodatkowy zapas do dowozu ponad stan bazy. Zwrot i wydanie w tej samej minucie księguj najpierw jako zwrot. Próba graniczna — Zwrot i wydanie w tej samej minucie.

## B-10807 · Skrzynki wędkarskie w gniazdach · IcefishTackleSlots

Sprawdź podany przydział skrzynek z przynętami i ciężarkami do gniazd palety według długości, szerokości i łącznej masy brutto z tarą w g. Zwróć wszystkie naruszenia z ID. Próba graniczna — Każda skrzynka pasuje wymiarami, ale tara powoduje przekroczenie limitu masy.

## B-10808 · Palety na sanie transportowe · IcefishSledLift

Podziel kolejkę palet ze złożonymi namiotami na maksymalne kolejne partie na sanie transportowe według masy w g i liczby miejsc. Wskaż pierwszą niemożliwą paletę. Próba graniczna — Pojedyncza paleta przekracza limit pustych sań.

## B-10809 · Wybór pomostu stanowiska · IcefishPierDock

Dla przyjazdu i czasu obsługi w ciągłych minutach znajdź najwcześniejszą wolną lukę w godzinach pracy każdego pomostu po odjęciu rezerwacji. Zwróć najlepszy pomost i czas oczekiwania albo odmowę. Styk z rezerwacją jest dozwolony. Próba graniczna — Obsługa kończy się dokładnie przy początku rezerwacji.

## B-10810 · Otwarcie stanowiska na lodzie · IcefishHoleRelease

Dla każdego stanowiska wyznacz pierwszą minutę dostępności wszystkich wymaganych kategorii sprzętu po odbiorach częściowych. Dla niegotowych wypisz braki. Próba graniczna — Ostatnia dostawa domyka dwie kategorie jednocześnie.

## B-10811 · Dostęp do skrzyń od tyłu · IcefishRearUnload

Dla niezależnych rzędów od drzwi naczepy i kolejności postojów wskaż na każdym postoju skrzynie, które trzeba chwilowo wyjąć, by dostać się do dostawy. Usuń dostarczone i odtwórz kolejność reszty. Wspólną przeszkodę licz raz na postój. Próba graniczna — Dwie dostawy na jednym postoju dzielą tę samą skrzynię zasłaniającą.

## B-10812 · Czy zdążę po zapasowe świdry · IcefishSpareAugers

Porównaj warianty objazdu przez magazyny mające wymaganą średnicę świdrów. Uwzględnij oba odcinki, godziny otwarcia i czas wydania. Spośród powrotów do terminu wybierz najkrótszy dystans, potem najwcześniejszy powrót. Odróżnij brak zapasu od spóźnienia. Próba graniczna — Magazyn z zapasem otwiera się za późno na powrót.

## B-10813 · Gdzie zostały świdry · IcefishAugerCustody

Odtwórz położenie każdego świdra z manifestu początkowego i przekazań między autem, stanowiskami i bazą. Przy niezgodnym nadawcy zwróć indeks pierwszego błędu i ostatni poprawny stan. Zdarzenia w tej samej minucie rozstrzygaj kolejnością wejścia. Próba graniczna — Przekazanie od stanowiska, które nie miało świdra.

## B-10814 · Kaucje za namioty lodowe · IcefishShelterBond

Dla wydanych namiotów i zwrotów do chwili rozliczenia policz zwolnioną i zatrzymaną kaucję według kwot w groszach z manifestu. Zwrot dokładnie w chwili rozliczenia uwzględnij, ponowny zwrot odrzuć. Sprawdź zachowanie sumy. Potrącenie ogranicz do kaucji. Próba graniczna — Koszt naprawy przewyższa kaucję jednego namiotu.

## B-10815 · Kursy zawodów na przełomie doby · IcefishMidnightLedger

Pogrupuj opłacone kursy zawodów według stanowiska i doby płatności. Zwróć liczbę kursów, przychód, koszty przypisane do tych kursów i saldo w groszach (PLN). Pomiń nieopłacone. Płatność dokładnie o północy trafia do kolejnej doby. Próba graniczna — Płatność dokładnie o północy należy do kolejnej doby.
