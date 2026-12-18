# S68 · Fala 73 · Parkiet dla podlaskich sal tanecznych

Propozycja scenariusza. Kierowca kompletuje paletową dostawę, planuje rozładunek, uzupełnia braki i odbiera zwroty. Każdy model działa osobno na danych zlecenia. Integracja z grą pozostaje osobnym krokiem.

Zaimplementuj czysty model Game.Gameplay.<nazwa z nagłówka> z typami zagnieżdżonymi. Dla kursu paletowego najpierw użyj CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown lub Incompatible zwróć status bez planu. Jedyna zależność gry to istniejący Gameplay/CargoFit.cs. Bez odwołań do nowych kart.

Parametry scenariusza wyłącznie z danych, przykłady WORKING_VALUE. Użyj całkowitych mm, mm², g, m tras, groszy i minut symulacji na ciągłej osi. Przedziały [od, do), obsługa może skończyć się na granicy. Zachowaj kolejność wejścia dla zdarzeń, pozostałe remisy według ID ordinal. Nie zmieniaj wejść. Odróżnij niewykonalność od błędnych danych, sprawdź zakresy, duplikaty definicji, brak ID i przepełnienie.

D102 pozostaje bez zmian. PLN, stała cena paliwa z danych, nowe oferty po 3 opłaconych dostawach klienta, jedna firma na profil, raport o północy symulacji. Bez zapisu salda, zmian UI, ruchu AI, świata, KTL, kierownic i migracji danych.

D107 · Każda karta dodaje własny model Gameplay, klasę B<numer>Tests w Tests/EditMode i obie .meta. Kompilacja i testy offline, Unity zbiorczo po integracji.

## B-4901 · Ile paczek zamówić? (ParquetRooms)

Zsumuj pola prostokątnych stref osobno dla każdego wzoru. Dodaj zapas w promilach z danych i zaokrąglij w górę do paczek dopiero po sumowaniu. Podaj nadwyżkę względem pola bez zapasu. Dwie części mieszczące się w jednej paczce mają dać jedną.

## B-4902 · Jednolity odcień sali (ParquetShade)

Wybierz jedną partię danego wzoru pokrywającą zamówienie po odjęciu rezerwacji i blokad. Minimalizuj wolną resztę. Przy braku podaj niedobór najlepszej partii. Nie łącz dwóch małych partii nawet przy wystarczającej sumie.

## B-4903 · Jodełka lewa i prawa (ParquetPairs)

Dla każdej partii policz pełne pary paczek lewych i prawych, przydziel je do żądanej liczby par w kolejności dostaw i wypisz pozostałe paczki obu stron. Sprawdź przeciwne nadwyżki różnych partii.

## B-4904 · Listwy przyścienne (ParquetBorder)

Od długości każdej ściany odejmij sumę długości unii otworów drzwiowych na tej ścianie. Dla każdego ciągłego fragmentu wylicz pełne sztuki do kupienia z zaokrągleniem w górę, bez przenoszenia ścinków. Sprawdź styk i nakładanie otworów oraz otwór poza ścianą.

## B-4905 · Palety pod długie paczki (ParquetCrate)

Dla identycznych paczek bez wystawania poza obrys porównaj dwa jednolite kierunki siatki na każdym typie palety. Ogranicz warstwy wysokością z podstawą i liczbę paczek ładownością netto. Wybierz typ wymagający najmniej palet, potem najmniej pustych miejsc. Sprawdź obrót i zerową pojemność.

## B-4906 · Które palety trzeba przestawić? (ParquetSequence)

Dla jednego rzędu od drzwi i ustalonej kolejności sal zdejmuj palety bieżącej sali. Policz obce palety wyjęte tymczasowo przed najgłębszą potrzebną i odłożone w tej samej kolejności. Zwróć ich ID na postój. Sprawdź wspólną przeszkodę dla dwóch palet i ponowne przestawienie na kolejnej sali.

## B-4907 · Rozładunek pod dachem (ParquetShelter)

Wybierz najwcześniejszy ciągły czas rozładunku po przyjeździe w godzinach pracy rampy. Na odkrytej rampie wyklucz wszystkie przedziały opadów, na zadaszonej pomiń opady. Zwróć rampę i oczekiwanie. Sprawdź koniec dokładnie z początkiem deszczu oraz nakładające się opady.

## B-4908 · Winda towarowa (ParquetLift)

Przy zadanej kolejności niepodzielnych palet podziel dostawę na najmniej kolejnych kursów windy ograniczonej masą brutto i liczbą miejsc. Podaj skład kursów lub pierwszą niemożliwą paletę. Sprawdź dokładny limit i pojedynczą zbyt ciężką paletę.

## B-4909 · Miejsce w suchej sali (ParquetStaging)

Z przedziałów zajęcia sali przez palety i jej pojemności oblicz szczyt zajęcia oraz pierwszy ciągły okres przekroczenia z maksymalnym niedoborem miejsc w tym okresie. Sprawdź jednoczesne wydanie i przyjęcie oraz dwa osobne przeciążenia.

## B-4910 · Kiedy można zacząć montaż? (ParquetRest)

Dla każdej wymaganej partii znajdź pierwszy nieprzerwany pobyt w docelowej sali trwający co najmniej tyle, ile wymaga scenariusz. Wyznacz pierwszy wspólny moment gotowości wszystkich wciąż obecnych partii, uwzględniając ponowne wniesienia i reset po wyniesieniu. Sprawdź rozłączne okna i brak partii.

## B-4911 · Odbiór zaplombowanych palet (ParquetSeal)

Porównaj manifest paleta–plomba z chronologicznymi skanami. Zwróć zgodne, brakujące, obce i wymagające wyjaśnienia palety. Identyczny skan ignoruj, sprzeczne skany i tę samą plombę na różnych paletach kieruj do wyjaśnienia. Sprawdź późniejszy konflikt po poprawnym skanie.

## B-4912 · Braki po otwarciu paczek (ParquetDamage)

Dla każdej paczki odejmij od deklaracji liczbę unikalnych numerów uszkodzonych klepek. Wypisz użyteczne sztuki według partii oraz brak względem potrzeb. Sprawdź dwie wady jednej klepki, ten sam numer w innej paczce i numer poza zakresem.

## B-4913 · Awaryjny dowóz przed montażem (ParquetRescue)

Wśród magazynów z wystarczającym zapasem tej samej partii wybierz najkrótszy dystans dodatkowy spełniający termin. Uwzględnij czas dojazdu, czekanie na otwarcie, kompletację przed zamknięciem i powrót. Przy remisie wybierz wcześniejszy powrót. Oddziel brak zapasu od spóźnienia. Sprawdź bliższy zamknięty magazyn.

## B-4914 · Zwrot całych paczek (ParquetCredit)

Z faktury i historii zaakceptowanych zwrotów wylicz możliwą korektę w groszach po cenie z pozycji faktury. Przyjmuj tylko nieotwarte paczki z tej pozycji w terminie włącznie, jednokrotnie po ID. Wypisz powody odmów. Sprawdź różne ceny tego samego wzoru i ponowny zwrot.

## B-4915 · Ostatni kurs po puste podstawy (ParquetSweep)

Dla ustalonej trasy i wolnych miejsc na aucie wybierz stosy pustych podstaw do zabrania. Każdy stos zajmuje jedno miejsce, mieści tylko jeden typ do limitu z danych i powstaje na jednym postoju. Maksymalizuj liczbę zabranych podstaw, przy remisie preferuj wcześniejszy postój. Podaj zaległości według miejsca i typu. Sprawdź mały stos przed pełnym.
