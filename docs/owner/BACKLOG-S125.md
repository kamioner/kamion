# S125 · Fala 130 · Turniej squasha na Podlasiu

Propozycja. Gracz kompletuje palety ze sprzętem na zawody squasha (piłeczki, owijki i kapsle, taśmy linii, okulary ochronne, listwy osłonowe, zestawy ręczników, rakiety, wózki z panelami i tablice wyników) dla podlaskich klubów, planuje okna rozładunku i objazdy oraz rozlicza kaucje i kursy na przełomie doby. Każdy model przyjmuje pełne dane scenariusza niezależnie od innych kart. Podłączenie do gry wymaga osobnego odbioru.

Czysty C# w `Game.Gameplay`, typy pomocnicze zagnieżdżone. Jedyna zależność poza biblioteką standardową to `game/Assets/_Project/Gameplay/CargoFit.cs` do odczytu. Przed obliczeniem dla kursu paletowego wywołaj `CargoFit.Check(CargoFit.Feature.Pallets, declared)`. Przy `Unknown` lub `Incompatible` zwróć werdykt bez wyniku. Nie zmieniaj wejścia. Rozróżnij błędne dane i niewykonalność. Sprawdź identyfikatory, odwołania, zakresy i przepełnienia. Zachowaj kolejność zdarzeń, pozostałe remisy rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i ciągłe całkowite minuty symulacji z oknami `[od, do)`. Parametry fikcyjnego scenariusza z danych, przykłady `WORKING_VALUE`.

D102 przewiduje PLN (w groszach), stałą cenę paliwa z pliku ustawień, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedną firmę na profil i raport dnia rozliczany o północy symulacji. Bez zmian UI, skórek, ruchu AI, scen, świata, KTL, kierownic i zapisu gry. D107 przewiduje testy offline (.NET SDK / Roslyn) i zbiorczy odbiór Unity.

## B-10601 · Piłeczki według kropki i masy · SquashBallDotMatch

Dla każdego kortu odfiltruj sprawne piłeczki o wymaganym kodzie kropki i masie w g mieszczącej się w domkniętym przedziale `[min, max]` z danych. Pokryj zapotrzebowanie sprawnymi sztukami i wypisz ID odrzucone jako uszkodzone, błędnego kodu lub poza zakresem. Masa równa granicy jest dopuszczalna. Próba graniczna — Piłeczka dokładnie na górnej granicy masy pokrywa zapotrzebowanie.

## B-10602 · Owijki i kapsle rakiet · SquashGripPairs

Według rozmiaru uchwytu i grubości owijki w mm zestaw pasującą owijkę z kapslem końcowym. Podaj maksimum pełnych kompletów oraz reszty każdego elementu. Nie łącz owijek i kapsli o różnym rozmiarze uchwytu ani różnej grubości nawet przy braku jednej sztuki. Próba graniczna — Zgodny rozmiar uchwytu, ale niezgodna grubość owijki.

## B-10603 · Cięcie taśmy linii kortu · SquashBoundaryTapeCuts

Z każdej rolki taśmy po odjęciu uszkodzonego początku i końca policz pełne odcinki linii o zadanej długości w mm z rzazem cięcia tylko między odcinkami. Zwróć sumę odcinków i braki do zamówienia. Próba graniczna — Ostatni odcinek kończy się dokładnie na krawędzi użytecznej części rolki.

## B-10604 · Okulary ochronne w seriach · SquashEyeguardLotOrder

Każdemu kortowi w kolejności zgłoszeń wydaj okulary ochronne z jednej najmniejszej wystarczającej partii wymaganego rozmiaru (remis po ID partii ordinal). Zwróć numery partii i niespełnione zgłoszenia. Próba graniczna — Nieudany przydział pozostawia pełny stan partii kolejnemu kortowi.

## B-10605 · Listwy osłonowe ścian · SquashNetPostSpan

Przydziel regulowane listwy osłonowe o domkniętych przedziałach dopuszczalnej szerokości `[min, max]` w mm do otworów kortów rosnąco po szerokości. Wybieraj wolną pasującą listwę z najniższym górnym limitem (remis po ID ordinal). Wypisz pary i braki. Próba graniczna — Najszerszy otwór wymaga jedynej uniwersalnej listwy.

## B-10606 · Zestawy ręczników na rozgrzewkę · SquashTowelPeak

Z rezerwacji drużyn na przedziały `[od, do)` oblicz szczyt równoczesnych wypożyczeń zestawów ręczników i mat chłodzących dla każdego rozmiaru oraz dodatkowy zapas do dowozu ponad stan klubu. Zwrot i wydanie w tej samej minucie księguj najpierw jako zwrot. Próba graniczna — Zwrot i wydanie w tej samej minucie.

## B-10607 · Rakiety w gniazdach skrzyni · SquashRacketSlotPack

Sprawdź podany przydział rakiet do gniazd skrzyni paletowej według długości, szerokości główki i łącznej masy z tarą skrzyni. Zwróć wszystkie naruszenia z ID (nie przerywaj na pierwszym). Próba graniczna — Każda rakieta pasuje wymiarami i masą, ale tara skrzyni powoduje przekroczenie limitu masy.

## B-10608 · Wózki z panelami do windy · SquashPanelLiftBatches

Podziel kolejkę palet ze szklanymi panelami i wózkami serwisowymi na maksymalne kolejne partie do windy według limitu masy i liczby miejsc. Zachowaj kolejność kolejki i wskaż pierwszą niemożliwą paletę. Próba graniczna — Pojedyncza paleta przekracza limit pustej windy.

## B-10609 · Wybór rampy klubu · SquashClubDockSlot

Dla przyjazdu i czasu obsługi znajdź najwcześniejszą wolną lukę w godzinach pracy każdej rampy po odjęciu rezerwacji `[od, do)`. Zwróć najlepszą rampę (najkrótsze oczekiwanie, remis po ID ordinal) i czas oczekiwania albo odmowę. Styk z rezerwacją jest dozwolony. Próba graniczna — Obsługa kończy się dokładnie przy początku rezerwacji.

## B-10610 · Otwarcie kortu meczowego · SquashCourtRelease

Dla każdego kortu wyznacz pierwszą minutę dostępności wszystkich wymaganych kategorii sprzętu po odbiorach częściowych. Dla niegotowych wypisz brakujące kategorie. Próba graniczna — Ostatnia dostawa domyka dwie kategorie jednocześnie.

## B-10611 · Dostęp do palet od tyłu · SquashRearUnload

Dla niezależnych rzędów liczonych od drzwi naczepy i kolejności klubów wskaż na każdym postoju palety, które trzeba chwilowo wyjąć, by dostać się do dostawy. Usuń dostarczone i odtwórz kolejność reszty. Wspólną przeszkodę licz raz na postój. Próba graniczna — Dwie dostawy na jednym postoju dzielą tę samą paletę zasłaniającą.

## B-10612 · Objazd po zapasowe naciągi · SquashSpareStrings

Porównaj warianty objazdu przez magazyny mające wymagany zapas sprawnego naciągu żądanej grubości. Uwzględnij oba odcinki, godziny otwarcia i czas wydania. Spośród powrotów do terminu wybierz najkrótszy dystans, potem najwcześniejszy powrót (remis po ID ordinal). Odróżnij brak zapasu od spóźnienia. Próba graniczna — Magazyn z zapasem otwiera się za późno na terminowy powrót.

## B-10613 · Piecza nad tablicami wyników · SquashScoreboardCustody

Odtwórz położenie każdej tablicy wyników z manifestu początkowego i listy przekazań między autem, klubami i bazą. Przy niezgodnym nadawcy lub nieznanym ID zwróć indeks pierwszego błędu i ostatni poprawny stan. Zdarzenia w tej samej minucie rozstrzygaj kolejnością wejścia. Próba graniczna — Przekazanie od klubu, który nie posiada tablicy.

## B-10614 · Kaucje za rakiety turniejowe · SquashLoanRacketBond

Dla wydanych rakiet turniejowych i zwrotów do chwili rozliczenia (włącznie) policz zwolnioną i zatrzymaną kaucję według kwot z manifestu. Ponowny zwrot odrzuć, potrącenie ogranicz do kaucji danej rakiety i sprawdź zachowanie sumy. Próba graniczna — Koszt naprawy przewyższa kaucję jednej rakiety.

## B-10615 · Raport dobowy turnieju · SquashMidnightLedger

Pogrupuj opłacone kursy turnieju według klubu i doby płatności (D102: PLN w groszach, stała cena paliwa z ustawień, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, 1 profil = 1 firma, raport o północy symulacji). Zwróć liczbę kursów, przychód, koszty przypisane do tych kursów i saldo. Pomiń nieopłacone. Płatność dokładnie o północy trafia do kolejnej doby. Próba graniczna — Płatność dokładnie o północy należy do kolejnej doby.
