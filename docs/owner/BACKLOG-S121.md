# S121 · Fala 126 · Turniej łuczniczy na Podlasiu

Propozycja. Gracz kompletuje palety ze strzałami, łukami, matami słomianymi, tarczami i stojakami dla torów łuczniczych, planuje kurs przed zawodami i rozlicza zwroty po turnieju. Każdy model przyjmuje pełne dane scenariusza niezależnie od innych kart. Podłączenie do gry wymaga osobnego odbioru.

Czysty C# w Game.Gameplay, typy pomocnicze zagnieżdżone. Jedyna zależność poza biblioteką standardową to game/Assets/_Project/Gameplay/CargoFit.cs do odczytu. Przed obliczeniem dla kursu paletowego wywołaj CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown i Incompatible zwróć werdykt bez wyniku. Nie zmieniaj wejścia. Rozróżnij błędne dane i niewykonalność. Sprawdź identyfikatory, odwołania, zakresy i przepełnienia. Zachowaj kolejność zdarzeń, pozostałe remisy rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i ciągłe całkowite minuty symulacji z oknami [od, do). Parametry fikcyjnego scenariusza z danych, przykłady WORKING_VALUE.

D102 przewiduje PLN, stałą cenę paliwa z ustawień, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedną firmę na profil i raport o północy symulacji. Bez zmian UI, skórek, ruchu AI, scen, świata, KTL, kierownic i zapisu gry. D107 przewiduje testy offline i zbiorczy odbiór Unity.

## B-10201 · Strzały według sztywności · ArcheryArrowSpine

Dla każdego łucznika odfiltruj strzały o sztywności (spine) mieszczącej się w domkniętym przedziale z danych. Pokryj zapotrzebowanie łucznika sprawnymi sztukami i wypisz ID poza zakresem. Sztywność równa granicy jest dopuszczalna. Próba graniczna — Strzała dokładnie na górnej granicy pokrywa zapotrzebowanie.

## B-10202 · Cięciwy do łuków · ArcheryBowstringPairs

Według długości łuku w mm i typu zakończenia zestaw pasujące cięciwy. Podaj maksimum kompletów i reszty każdego rodzaju. Nie łącz cięciw różnych długości ani typów nawet przy niedoborze jednej sztuki. Próba graniczna — Równa długość, ale niezgodny typ zakończenia.

## B-10203 · Cięcie mat słomianych · ArcheryTargetButtCut

Z każdej rolki maty słomianej po odjęciu uszkodzonych końców policz pełne pasy na tarczownice o zadanej szerokości z rzazem tylko między pasami. Zwróć sumę i braki do zamówienia. Próba graniczna — Ostatni pas kończy się dokładnie na krawędzi rolki.

## B-10204 · Tarcze papierowe w seriach · ArcheryFaceLotOrder

Każdemu stanowisku w kolejności zgłoszeń wydaj tarcze papierowe z jednej najmniejszej wystarczającej partii wymaganego formatu i punktacji. Zwróć numery partii i niespełnione zgłoszenia. Próba graniczna — Nieudany przydział pozostawia pełny stan partii kolejnemu stanowisku.

## B-10205 · Stojaki regulowane · ArcheryStandSpan

Przydziel stojaki o domkniętych przedziałach dopuszczalnej szerokości tarczownicy do tarczownic rosnąco po szerokości. Wybieraj wolny pasujący stojak z najniższym górnym limitem. Wypisz pary i braki. Próba graniczna — Szersza tarczownica wymaga jedynego uniwersalnego stojaka.

## B-10206 · Kołczany na rozgrzewkę · ArcheryQuiverPeak

Z rezerwacji serii oblicz szczyt równoczesnych wypożyczeń kołczanów dla każdego rozmiaru oraz dodatkowy zapas do dowozu ponad stan toru. Zwrot i wydanie w tej samej minucie księguj najpierw jako zwrot. Próba graniczna — Zwrot i wydanie w tej samej minucie.

## B-10207 · Ochraniacze w gniazdach · ArcheryGuardSlots

Sprawdź podany przydział ochraniaczy przedramienia i skór na palce do gniazd palety według długości, grubości i łącznej masy z tarą. Zwróć wszystkie naruszenia z ID. Próba graniczna — Każdy ochraniacz pasuje wymiarami, ale tara powoduje przekroczenie limitu masy.

## B-10208 · Siatki ochronne do windy · ArcheryBackstopLift

Podziel kolejkę palet ze zwiniętymi siatkami przechwytującymi na maksymalne kolejne partie do windy według masy i liczby miejsc. Wskaż pierwszą niemożliwą paletę. Próba graniczna — Pojedyncza paleta przekracza limit pustej windy.

## B-10209 · Wybór rampy toru · ArcheryRangeDock

Dla przyjazdu i czasu obsługi znajdź najwcześniejszą wolną lukę w godzinach pracy każdej rampy po odjęciu rezerwacji. Zwróć najlepszą rampę i czas oczekiwania albo odmowę. Styk z rezerwacją jest dozwolony. Próba graniczna — Obsługa kończy się dokładnie przy początku rezerwacji.

## B-10210 · Otwarcie osi strzeleckiej · ArcheryLaneRelease

Dla każdej osi wyznacz pierwszą minutę dostępności wszystkich wymaganych kategorii sprzętu po odbiorach częściowych. Dla niegotowych wypisz braki. Próba graniczna — Ostatnia dostawa domyka dwie kategorie jednocześnie.

## B-10211 · Dostęp do palet od tyłu · ArcheryRearUnload

Dla niezależnych rzędów od drzwi naczepy i kolejności torów wskaż na każdym postoju palety, które trzeba chwilowo wyjąć, by dostać się do dostawy. Usuń dostarczone i odtwórz kolejność reszty. Wspólną przeszkodę licz raz na postój. Próba graniczna — Dwie dostawy na jednym postoju dzielą tę samą paletę zasłaniającą.

## B-10212 · Czy zdążę po zapasowe strzały · ArcherySpareArrows

Porównaj warianty objazdu przez magazyny mające wymaganą sztywność strzał. Uwzględnij oba odcinki, godziny otwarcia i czas wydania. Spośród powrotów do terminu wybierz najkrótszy dystans, potem najwcześniejszy powrót. Odróżnij brak zapasu od spóźnienia. Próba graniczna — Magazyn z zapasem otwiera się za późno na powrót.

## B-10213 · Gdzie zostały sygnalizatory czasu · ArcheryTimerCustody

Odtwórz położenie każdego sygnalizatora linii strzelań z manifestu początkowego i przekazań między autem, torami i bazą. Przy niezgodnym nadawcy zwróć indeks pierwszego błędu i ostatni poprawny stan. Zdarzenia w tej samej minucie rozstrzygaj kolejnością wejścia. Próba graniczna — Przekazanie od toru, który nie miał sygnalizatora.

## B-10214 · Kaucje za łuki klubowe · ArcheryBowBond

Dla wydanych łuków klubowych i zwrotów do chwili rozliczenia policz zwolnioną i zatrzymaną kaucję według kwot z manifestu. Zwrot dokładnie w chwili rozliczenia uwzględnij, ponowny zwrot odrzuć. Sprawdź zachowanie sumy. Potrącenie ogranicz do kaucji. Próba graniczna — Koszt naprawy przewyższa kaucję jednego łuku.

## B-10215 · Kursy na przełomie dnia · ArcheryMidnightLedger

Pogrupuj opłacone kursy turnieju według toru i doby płatności. Zwróć liczbę kursów, przychód, koszty przypisane do tych kursów i saldo. Pomiń nieopłacone. Płatność dokładnie o północy trafia do kolejnej doby. Próba graniczna — Płatność dokładnie o północy należy do kolejnej doby.
