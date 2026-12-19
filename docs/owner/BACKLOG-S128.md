# S128 · Fala 133 · Przegląd orkiestr dętych na Podlasiu

Propozycja. Gracz kompletuje palety z instrumentami dętymi, perkusją marszową, pulpitami, partyturami i podestami scenicznymi dla lokalnych domów kultury i amfiteatrów, planuje kurs przed przeglądem i rozlicza zwroty po koncercie. Każdy model przyjmuje pełne dane scenariusza niezależnie od innych kart. Podłączenie do gry wymaga osobnego odbioru.

Czysty C# w `Game.Gameplay`, typy pomocnicze zagnieżdżone. Jedyna zależność poza biblioteką standardową to `game/Assets/_Project/Gameplay/CargoFit.cs` do odczytu. Przed obliczeniem dla sprzętu na paletach wywołaj `CargoFit.Check(CargoFit.Feature.Pallets, declared)`. Przy `Unknown` i `Incompatible` zwróć werdykt bez wyniku. Nie zmieniaj wejścia. Rozróżnij błędne dane i niewykonalność. Sprawdź identyfikatory, odwołania, zakresy i przepełnienia. Zachowaj kolejność zdarzeń, pozostałe remisy rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i ciągłe całkowite minuty symulacji z oknami `[od, do)`. Parametry fikcyjnego scenariusza z danych, przykłady `WORKING_VALUE`.

D102 przewiduje PLN (w groszach), stałą cenę paliwa z pliku ustawień (dane, nie kod), nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedną firmę na profil i raport dnia o północy symulacji. D103 (ruch AI), D104 (KTL), D105 (skórki UI), D106 (HDD) i kierownice są poza zakresem tej fali. Bez zmian UI, skórek, ruchu AI, scen, świata, KTL, kierownic i zapisu gry. D107 przewiduje testy offline i zbiorczy odbiór Unity.

## B-10901 · Futerały i wagi instrumentów · BrassCaseMassMatch

Dla każdej sekcji orkiestry odfiltruj sprawne futerały odpowiadające wymaganemu typowi instrumentu o masie w g mieszczącej się w domkniętym przedziale `[min, max]` z danych. Pokryj zapotrzebowanie sprawnymi sztukami i wypisz ID odrzucone jako uszkodzone, błędnego typu lub poza zakresem. Masa równa granicy jest dopuszczalna. Próba graniczna — Futerał dokładnie na górnej granicy masy pokrywa zapotrzebowanie.

## B-10902 · Zestawy ustnik–tłumik · BrassMouthpiecePairs

Według kalibru w mm i klasy wykończenia zestaw pasujące pary ustnik i tłumik. Podaj maksimum kompletów i reszty każdego rodzaju. Nie łącz elementów różnych kalibrów ani wykończeń nawet przy niedoborze jednej sztuki. Próba graniczna — Równy kaliber, ale niezgodna klasa wykończenia.

## B-10903 · Cięcie filcu do kufrów · BrassFeltStripCut

Z każdej rolki filcu ochronnego po odjęciu uszkodzonych końców policz pełne pasy wyściółki o zadanej długości w mm z rzazem tylko między pasami. Zwróć sumę i braki do zamówienia. Próba graniczna — Ostatni pas kończy się dokładnie na krawędzi rolki.

## B-10904 · Nuty marszowe w seriach · BrassScoreLotOrder

Każdej orkiestrze w kolejności zgłoszeń wydaj komplety partytur z jednej najmniejszej wystarczającej partii wymaganego programu i tonacji. Zwróć numery partii i niespełnione zgłoszenia. Próba graniczna — Nieudany przydział pozostawia pełny stan partii kolejnej orkiestrze.

## B-10905 · Pulpity do wysokości krzeseł · BrassStandSpanFit

Przydziel regulowane pulpity nutowe o domkniętych przedziałach wysokości w mm do stanowisk rosnąco po wymaganej wysokości. Wybieraj wolny pasujący pulpit z najniższym górnym limitem. Wypisz pary i braki. Próba graniczna — Wyższe stanowisko wymaga jedynego uniwersalnego pulpitu.

## B-10906 · Szelki marszowe na paradę · BrassHarnessPeak

Z harmonogramu prób i parad oblicz szczyt równoczesnych wypożyczeń szelek marszowych dla każdego rozmiaru oraz dodatkowy zapas do dowozu ponad stan magazynu. Zwrot i wydanie w tej samej minucie księguj najpierw jako zwrot. Próba graniczna — Zwrot i wydanie w tej samej minucie.

## B-10907 · Bębny i czynele w gniazdach · BrassPercussionSlots

Sprawdź podany przydział bębnów, werbli i talerzy do gniazd palety według średnicy, wysokości i łącznej masy z tarą w g. Zwróć wszystkie naruszenia z ID. Próba graniczna — Każdy instrument pasuje wymiarami, ale tara powoduje przekroczenie limitu masy.

## B-10908 · Podesty sceniczne do windy · BrassRiserLiftBatches

Podziel kolejkę palet ze złożonymi podestami dla sekcji blaszanej na maksymalne kolejne partie do windy scenicznej według masy i liczby miejsc. Wskaż pierwszą niemożliwą paletę. Próba graniczna — Pojedyncza paleta przekracza limit pustej windy.

## B-10909 · Wybór rampy amfiteatru · BrassStageDockSlot

Dla przyjazdu i czasu obsługi znajdź najwcześniejszą wolną lukę w godzinach pracy każdej rampy amfiteatru po odjęciu rezerwacji. Zwróć najlepszą rampę i czas oczekiwania albo odmowę. Styk z rezerwacją jest dozwolony. Próba graniczna — Obsługa kończy się dokładnie przy początku rezerwacji.

## B-10910 · Otwarcie estrad koncertowych · BrassBandstandRelease

Dla każdej estrady wyznacz pierwszą minutę dostępności wszystkich wymaganych kategorii sprzętu po odbiorach częściowych. Dla niegotowych wypisz braki. Próba graniczna — Ostatnia dostawa domyka dwie kategorie jednocześnie.

## B-10911 · Dostęp do skrzyń od tyłu · BrassRearUnload

Dla niezależnych rzędów od drzwi naczepy i kolejności postojów orkiestr wskaż na każdym postoju palety, które trzeba chwilowo wyjąć, by dostać się do dostawy. Usuń dostarczone i odtwórz kolejność reszty. Wspólną przeszkodę licz raz na postój. Próba graniczna — Dwie dostawy na jednym postoju dzielą tę samą paletę zasłaniającą.

## B-10912 · Objazd po zapasowe stroiki · BrassSpareReeds

Porównaj warianty objazdu przez sklepy muzyczne mające wymagane stroiki i oliwki do wentyli. Uwzględnij oba odcinki, godziny otwarcia i czas wydania. Spośród powrotów do terminu wybierz najkrótszy dystans, potem najwcześniejszy powrót. Odróżnij brak zapasu od spóźnienia. Próba graniczna — Sklep z zapasem otwiera się za późno na powrót.

## B-10913 · Piecza nad metronomami · BrassMetronomeCustody

Odtwórz położenie każdego metronomu i kamertonu referencyjnego z manifestu początkowego i przekazań między autem, estradami i bazą. Przy niezgodnym nadawcy zwróć indeks pierwszego błędu i ostatni poprawny stan. Zdarzenia w tej samej minucie rozstrzygaj kolejnością wejścia. Próba graniczna — Przekazanie od estrady, która nie miała metronomu.

## B-10914 · Kaucje za instrumenty wypożyczane · BrassLoanHornBond

Dla wydanych instrumentów wypożyczanych i zwrotów do chwili rozliczenia policz zwolnioną i zatrzymaną kaucję według kwot w groszach z manifestu. Zwrot dokładnie w chwili rozliczenia uwzględnij, ponowny zwrot odrzuć. Sprawdź zachowanie sumy. Potrącenie ogranicz do kaucji. Próba graniczna — Koszt naprawy przewyższa kaucję jednego instrumentu.

## B-10915 · Raport dobowy przeglądu · BrassMidnightLedger

Pogrupuj opłacone kursy przeglądu orkiestr według domu kultury i doby płatności. Zwróć liczbę kursów, przychód, koszty przypisane do tych kursów i saldo w groszach. Pomiń nieopłacone. Płatność dokładnie o północy trafia do kolejnej doby. Próba graniczna — Płatność dokładnie o północy należy do kolejnej doby.
