# S129 · Fala 134 · Przegląd teatrów lalek na Podlasiu

Propozycja. Gracz kompletuje skrzynie z lalkami, krzyżaki i linki, beli czarnego aksamitu na kulisy, programy, statywy pod parawany, zestawy odsłuchowe i reflektory dla objazdowego przeglądu teatrów lalek na Podlasiu, planuje podjazdy, rozładunek i objazd po element zapasowy oraz rozlicza kaucje i kursy na przełomie doby. Każdy model przyjmuje pełne dane scenariusza niezależnie od innych kart. Podłączenie do gry wymaga osobnego odbioru.

Czysty C# w `Game.Gameplay`, typy pomocnicze zagnieżdżone. Jedyna zależność poza biblioteką standardową to `game/Assets/_Project/Gameplay/CargoFit.cs` do odczytu. Przed obliczeniem dla kursu paletowego wywołaj `CargoFit.Check(CargoFit.Feature.Pallets, declared)`. Przy `Unknown` lub `Incompatible` zwróć werdykt bez wyniku. Nie zmieniaj wejścia. Rozróżnij błędne dane i niewykonalność. Sprawdź identyfikatory, odwołania, zakresy i przepełnienia. Zachowaj kolejność zdarzeń, pozostałe remisy rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i ciągłe całkowite minuty symulacji z oknami `[od, do)`. Parametry fikcyjnego scenariusza z danych, przykłady `WORKING_VALUE`.

D102 przewiduje PLN (w groszach), stałą cenę paliwa z pliku ustawień, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedną firmę na profil i raport dnia rozliczany o północy symulacji. Bez zmian UI, skórek, ruchu AI, scen, świata, KTL, kierownic i zapisu gry. D107 przewiduje testy offline (.NET SDK / Roslyn) i zbiorczy odbiór Unity.

## B-11001 · Dobór skrzyń do lalek według wysokości · PuppetBoxSpan

Dla każdego spektaklu odfiltruj lalki o wysokości w mm mieszczącej się w domkniętym przedziale `[min, max]` dopasowanej skrzyni transportowej. Pokryj zapotrzebowanie sprawnymi sztukami i wypisz ID poza zakresem lub uszkodzone. Wysokość równa granicy jest dopuszczalna. Próba graniczna — Lalka dokładnie na górnej granicy mieści się w skrzyni i pokrywa zapotrzebowanie.

## B-11002 · Parowanie krzyżaków i linek · PuppetCrossbarPairs

Według typu sterowania i długości linki w mm zestaw krzyżak z pasującym kompletem linek. Podaj maksimum pełnych par oraz reszty każdego rodzaju. Nie łącz różnych typów sterowania ani długości nawet przy niedoborze jednej sztuki. Próba graniczna — Równa długość linki, ale niezgodny typ sterowania.

## B-11003 · Cięcie czarnego aksamitu na kulisy · PuppetCurtainCuts

Z każdej beli tkaniny po odjęciu uszkodzonych końców policz pełne pasy kulis o zadanej długości z zapasem na szew tylko między pasami. Zwróć sumę i braki do zamówienia. Próba graniczna — Ostatni pas kończy się dokładnie na krawędzi beli.

## B-11004 · Wydawanie programów z jednej serii · PuppetProgramLotOrder

Każdej scenie w kolejności zgłoszeń wydaj programy z jednej najmniejszej wystarczającej serii wymaganego tytułu i języka. Zwróć numery serii i niespełnione zgłoszenia. Próba graniczna — Nieudany przydział pozostawia pełny stan serii kolejnej scenie.

## B-11005 · Przydział statywów pod parawany · PuppetStandSpan

Przydziel statywy o domkniętych przedziałach dopuszczalnej szerokości parawanu do parawanów rosnąco po szerokości. Wybieraj wolny pasujący statyw z najniższym górnym limitem. Wypisz pary i braki. Próba graniczna — Szerszy parawan wymaga jedynego uniwersalnego statywu.

## B-11006 · Szczyt wypożyczeń zestawów odsłuchowych · PuppetHeadsetPeak

Z rezerwacji prób i spektakli oblicz szczyt równoczesnych wypożyczeń zestawów słuchawkowych dla każdego rozmiaru oraz dodatkowy zapas do dowozu ponad stan sali. Zwrot i wydanie w tej samej minucie księguj najpierw jako zwrot. Próba graniczna — Zwrot i wydanie w tej samej minucie.

## B-11007 · Walidacja rekwizytów w gniazdach skrzyni · PuppetPropCrateSlots

Sprawdź podany przydział rekwizytów do przegródek skrzyni według długości, grubości i łącznej masy z tarą. Zwróć wszystkie naruszenia z ID. Próba graniczna — Każdy rekwizyt pasuje wymiarami, ale tara powoduje przekroczenie limitu masy.

## B-11008 · Partie scenografii do windy towarowej · PuppetStageLift

Podziel kolejkę palet ze złożonymi elementami sceny na maksymalne kolejne partie do windy według masy i liczby miejsc. Wskaż pierwszą niemożliwą paletę. Próba graniczna — Pojedyncza paleta przekracza limit pustej windy.

## B-11009 · Wybór podjazdu rozładunkowego przy domu kultury · PuppetVenueDock

Dla przyjazdu i czasu obsługi znajdź najwcześniejszą wolną lukę w godzinach pracy każdego podjazdu po odjęciu rezerwacji. Zwróć najlepszy podjazd i czas oczekiwania albo odmowę. Styk z rezerwacją jest dozwolony. Próba graniczna — Obsługa kończy się dokładnie przy początku rezerwacji.

## B-11010 · Gotowość sceny po dostawach częściowych · PuppetStageRelease

Dla każdej sceny wyznacz pierwszą minutę dostępności wszystkich wymaganych kategorii wyposażenia po odbiorach częściowych. Dla niegotowych wypisz braki. Próba graniczna — Ostatnia dostawa domyka dwie kategorie jednocześnie.

## B-11011 · Dostęp do skrzyń od drzwi naczepy · PuppetRearUnload

Dla niezależnych rzędów od drzwi naczepy i kolejności scen wskaż na każdym postoju skrzynie, które trzeba chwilowo wyjąć, by dostać się do dostawy. Usuń dostarczone i odtwórz kolejność reszty. Wspólną przeszkodę licz raz na postój. Próba graniczna — Dwie dostawy na jednym postoju dzielą tę samą skrzynię zasłaniającą.

## B-11012 · Objazd po zapasową lalkę lub reflektor · PuppetSpareRun

Porównaj warianty objazdu przez magazyny zespołów mające wymaganą kategorię elementu zapasowego. Uwzględnij oba odcinki, godziny otwarcia i czas wydania. Spośród powrotów do terminu wybierz najkrótszy dystans, potem najwcześniejszy powrót. Odróżnij brak zapasu od spóźnienia. Próba graniczna — Magazyn z zapasem otwiera się za późno na powrót.

## B-11013 · Ewidencja przekazań reflektorów scenicznych · PuppetLampCustody

Odtwórz położenie każdego reflektora scenicznego z manifestu początkowego i przekazań między autem, scenami i magazynem. Przy niezgodnym nadawcy zwróć indeks pierwszego błędu i ostatni poprawny stan. Zdarzenia w tej samej minucie rozstrzygaj kolejnością wejścia. Próba graniczna — Przekazanie ze sceny, które nie miała reflektora.

## B-11014 · Kaucje za wypożyczone parawany i skrzynie · PuppetSetBond

Dla każdego zespołu policz kaucje w groszach za wypożyczone parawany i skrzynie według modelu i liczby dni, wskaż przeterminowane oraz sumę na teatr. Rozliczaj w PLN zgodnie z D102. Próba graniczna — Kaucja naliczona dokładnie do górnego limitu teatru.

## B-11015 · Rozliczenie dobowe przeglądu o północy · PuppetMidnightLedger

Podziel kursy na doby symulacji według północy i przygotuj raport dnia z płatnościami; płatność dokładnie o północy trafia do kolejnej doby. Uwzględnij D102 (PLN, stała cena paliwa z ustawień, stały klient po 3 udanych opłaconych dostawach, 1 profil = 1 firma). Próba graniczna — Płatność dokładnie o północy trafia do następnej doby.
