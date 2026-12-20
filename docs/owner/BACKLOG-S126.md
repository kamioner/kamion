# S126 · Fala 131 · Zlot ornitologiczny nad Biebrzą

Propozycja. Gracz kompletuje palety z lunetami, statywami, lornetkami, budkami lęgowymi, panelami czatowni, siatkami maskującymi i zestawami obrączkarskimi dla wież i punktów obserwacyjnych nad Biebrzą, planuje kurs przed świtem i rozlicza zwroty po zlocie. Każdy model przyjmuje pełne dane scenariusza niezależnie od innych kart. Podłączenie do gry wymaga osobnego odbioru.

Czysty C# w Game.Gameplay, typy pomocnicze zagnieżdżone. Jedyna zależność poza biblioteką standardową to game/Assets/_Project/Gameplay/CargoFit.cs do odczytu. Przed obliczeniem dla kursu paletowego wywołaj CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown i Incompatible zwróć werdykt bez wyniku. Nie zmieniaj wejścia. Rozróżnij błędne dane i niewykonalność. Sprawdź identyfikatory, odwołania, zakresy i przepełnienia. Zachowaj kolejność zdarzeń, pozostałe remisy rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i ciągłe całkowite minuty symulacji z oknami [od, do). Parametry fikcyjnego scenariusza z danych, przykłady WORKING_VALUE.

D102 przewiduje PLN, stałą cenę paliwa z ustawień, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedną firmę na profil i raport o północy symulacji. Bez zmian UI, skórek, ruchu AI, scen, świata, KTL, kierownic i zapisu gry. D107 przewiduje testy offline i zbiorczy odbiór Unity.

## B-10701 · Lunety według średnicy obiektywu · BirdingScopeMatch

Dla każdego punktu obserwacyjnego odfiltruj sprawne lunety o średnicy obiektywu w mm mieszczącej się w domkniętym przedziale [min, max] z danych i wymaganym typie pryzmatu. Pokryj zapotrzebowanie punktu sprawnymi sztukami i wypisz ID odrzucone jako uszkodzone, niezgodnego typu lub poza zakresem. Średnica równa granicy jest dopuszczalna. Próba graniczna — Luneta dokładnie na górnej granicy średnicy pokrywa zapotrzebowanie.

## B-10702 · Statywy i głowice według gwintu · BirdingTripodPairs

Według rozmiaru gwintu mocowania i nośności nominalnej w g zestaw pasujące statywy z głowicami kulowymi lub olejowymi. Podaj maksimum kompletów i reszty każdego rodzaju. Nie łącz statywów i głowic różnych gwintów ani klas nośności nawet przy niedoborze jednej sztuki. Próba graniczna — Zgodny gwint, ale niezgodna klasa nośności.

## B-10703 · Cięcie siatek maskujących · BirdingNetCut

Z każdej belki siatki maskującej w mm po odjęciu uszkodzonych końców policz pełne arkusze na ściany czatowni o zadanej szerokości z naddatkiem cięcia tylko między arkuszami. Zwróć sumę pełnych arkuszy i braki do zamówienia. Próba graniczna — Ostatni arkusz kończy się dokładnie na krawędzi belki.

## B-10704 · Budki lęgowe w partiach · BirdingNestBoxLots

Każdemu stanowisku w kolejności zgłoszeń wydaj budki lęgowe z jednej najmniejszej wystarczającej partii wymaganego typu i średnicy otworu wlotowego w mm. Zwróć numery partii i niespełnione zgłoszenia. Próba graniczna — Nieudany przydział pozostawia pełny stan partii kolejnemu stanowisku.

## B-10705 · Lornetki według rozstawu oczu · BirdingBinocularSpan

Przydziel lornetki o domkniętych przedziałach regulacji rozstawu źrenic w mm do uczestników rosnąco po wymaganym rozstawie. Wybieraj wolną pasującą lornetkę z najniższym górnym limitem regulacji. Wypisz pary i braki. Próba graniczna — Szerszy rozstaw wymaga jedynej uniwersalnej lornetki.

## B-10706 · Radiostacje terenowe na świt · BirdingRadioPeak

Z rezerwacji patroli oblicz szczyt równoczesnych wypożyczeń radiostacji dla każdego pasma kanałowego oraz dodatkowy zapas do dowozu ponad stan bazy. Zwrot i wydanie w tej samej minucie księguj najpierw jako zwrot. Próba graniczna — Zwrot i wydanie w tej samej minucie.

## B-10707 · Zestawy obrączkarskie w gniazdach · BirdingRingCaseSlots

Sprawdź podany przydział skrzynek z obrączkami i szczypcami do gniazd palety według długości, szerokości i łącznej masy brutto z tarą w g. Zwróć wszystkie naruszenia z ID. Próba graniczna — Każda skrzynka pasuje wymiarami, ale tara powoduje przekroczenie limitu masy.

## B-10708 · Panele czatowni na wózek pomostowy · BirdingHideLift

Podziel kolejkę palet z panelami składanych czatowni na maksymalne kolejne partie na wózek pomostowy według masy w g i liczby miejsc. Wskaż pierwszą niemożliwą paletę. Próba graniczna — Pojedyncza paleta przekracza limit pustego wózka.

## B-10709 · Wybór przystani punktu · BirdingPierDock

Dla przyjazdu i czasu obsługi w ciągłych minutach znajdź najwcześniejszą wolną lukę w godzinach pracy każdej przystani po odjęciu rezerwacji. Zwróć najlepszą przystań i czas oczekiwania albo odmowę. Styk z rezerwacją jest dozwolony. Próba graniczna — Obsługa kończy się dokładnie przy początku rezerwacji.

## B-10710 · Otwarcie wieży obserwacyjnej · BirdingTowerRelease

Dla każdej wieży wyznacz pierwszą minutę dostępności wszystkich wymaganych kategorii sprzętu po odbiorach częściowych. Dla niegotowych wypisz braki. Próba graniczna — Ostatnia dostawa domyka dwie kategorie jednocześnie.

## B-10711 · Dostęp do skrzyń od tyłu · BirdingRearUnload

Dla niezależnych rzędów od drzwi naczepy i kolejności postojów wskaż na każdym postoju skrzynie, które trzeba chwilowo wyjąć, by dostać się do dostawy. Usuń dostarczone i odtwórz kolejność reszty. Wspólną przeszkodę licz raz na postój. Próba graniczna — Dwie dostawy na jednym postoju dzielą tę samą skrzynię zasłaniającą.

## B-10712 · Czy zdążę po zapasowe akumulatory · BirdingSpareBattery

Porównaj warianty objazdu przez magazyny mające wymaganą pojemność akumulatorów do latarek czołowych. Uwzględnij oba odcinki, godziny otwarcia i czas wydania. Spośród powrotów do terminu wybierz najkrótszy dystans, potem najwcześniejszy powrót. Odróżnij brak zapasu od spóźnienia. Próba graniczna — Magazyn z zapasem otwiera się za późno na powrót.

## B-10713 · Gdzie zostały osłony obiektywów · BirdingLensCustody

Odtwórz położenie każdej osłony obiektywu i filtru przeciwdeszczowego z manifestu początkowego i przekazań między autem, wieżami i bazą. Przy niezgodnym nadawcy zwróć indeks pierwszego błędu i ostatni poprawny stan. Zdarzenia w tej samej minucie rozstrzygaj kolejnością wejścia. Próba graniczna — Przekazanie od wieży, która nie miała osłony.

## B-10714 · Kaucje za lunety grupowe · BirdingOpticsBond

Dla wydanych lunet grupowych i zwrotów do chwili rozliczenia policz zwolnioną i zatrzymaną kaucję według kwot w groszach z manifestu. Zwrot dokładnie w chwili rozliczenia uwzględnij, ponowny zwrot odrzuć. Sprawdź zachowanie sumy. Potrącenie ogranicz do kaucji. Próba graniczna — Koszt naprawy przewyższa kaucję jednej lunety.

## B-10715 · Kursy zlotu na przełomie doby · BirdingMidnightLedger

Pogrupuj opłacone kursy zlotu według punktu obserwacyjnego i doby płatności. Zwróć liczbę kursów, przychód, koszty przypisane do tych kursów i saldo w groszach (PLN). Pomiń nieopłacone. Płatność dokładnie o północy trafia do kolejnej doby. Próba graniczna — Płatność dokładnie o północy należy do kolejnej doby.
