# S116 · Fala 121 · Turniej tenisa stołowego na Podlasiu

Propozycja. Gracz kompletuje palety ze stołami, rakietkami i piłeczkami dla hal, planuje kurs przed meczami i rozlicza zwroty po turnieju. Każdy model przyjmuje pełne dane scenariusza niezależnie od innych kart. Podłączenie do gry wymaga osobnego odbioru.

Czysty C# w Game.Gameplay, typy pomocnicze zagnieżdżone. Jedyna zależność poza biblioteką standardową to game/Assets/_Project/Gameplay/CargoFit.cs do odczytu. Przed obliczeniem dla kursu paletowego wywołaj CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown i Incompatible zwróć werdykt bez wyniku. Nie zmieniaj wejścia. Rozróżnij błędne dane i niewykonalność. Sprawdź identyfikatory, odwołania, zakresy i przepełnienia. Zachowaj kolejność zdarzeń, pozostałe remisy rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i ciągłe całkowite minuty symulacji z oknami [od, do). Parametry fikcyjnego scenariusza z danych, przykłady WORKING_VALUE.

D102 przewiduje PLN, stałą cenę paliwa z ustawień, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedną firmę na profil i raport o północy symulacji. Bez zmian UI, skórek, ruchu AI, scen, świata, KTL, kierownic i zapisu gry. D107 przewiduje testy offline i zbiorczy odbiór Unity.

## B-9701 · Komplety stołów z siatkami · TableTennisTableKits

Zlicz sprawne stoły i siatki według rozmiaru. Wyznacz pełne komplety, luźne sztuki i braki na rozmiar. Nie łącz stołu z siatką innego rozmiaru nawet przy niedoborze jednej sztuki.

## B-9702 · Rakietki do futerałów · TableTennisPaddleCases

Przydziel rakietki od najcięższej do wolnych futerałów o najmniejszym wystarczającym limicie masy. Zwróć pary ID i niewysłane rakietki. Masa równa limitowi pasuje.

## B-9703 · Piłeczki w tubach · TableTennisBallTubes

Dla każdej hali zsumuj zapotrzebowanie meczów według klasy piłeczek i zaokrąglij do pełnych tub. Podaj nadmiar sztuk. Hale nie dzielą tuby.

## B-9704 · Bandy wokół stołów · TableTennisSurrounds

Przydziel bandy o wystarczającej długości do stołów rosnąco po obwodzie. Wybieraj wolną pasującą z najkrótszym wystarczającym zapasem. Wypisz pary i braki. Długość równa obwodowi pasuje.

## B-9705 · Numeracja tabliczek stołów · TableTennisTableNumbers

Dla hali sprawdź dostawę numerowanych tabliczek od pierwszego do ostatniego wymaganego numeru. Zwróć zwarte zakresy luk i powtórzone numery różnych sztuk. Sprawdź lukę na końcu.

## B-9706 · Nacisk na skrzynie · TableTennisCrateMass

Dla stosu od dołu do góry policz masę nad każdą skrzynią i zapas do jej limitu. Wskaż wszystkie przeciążenia. Nie wliczaj masy własnej skrzyni do jej nacisku z góry.

## B-9707 · Wybór rampy hali · TableTennisDockChoice

Dla przyjazdu i czasu obsługi znajdź najwcześniejszą wolną lukę w godzinach pracy każdej rampy po odjęciu rezerwacji. Zwróć najlepszą rampę i oczekiwanie albo odmowę. Styk z rezerwacją jest dozwolony.

## B-9708 · Otwarcie stołów przed meczem · TableTennisTableDeadline

Wyznacz dla każdego stołu czas gotowości z najpóźniejszego przyjazdu wymaganych palet i czasu montażu. Zwróć zapas do meczu lub listę braków. Jedna spóźniona wspólna paleta wpływa na wszystkie korzystające stoły.

## B-9709 · Dostęp do palet od tyłu · TableTennisRearAccess

Dla niezależnych rzędów od drzwi i kolejności hal wskaż na każdym postoju palety, które trzeba chwilowo wyjąć, by dostać się do dostawy. Usuń dostarczone, odtwórz kolejność reszty. Wspólną przeszkodę licz raz na postój.

## B-9710 · Wymiana stołów na postoju · TableTennisSwapLoad

Na każdym postoju najpierw zdejmij wskazane stoły, potem załaduj zwroty. Śledź masę i miejsca paletowe, zwróć szczyty oraz pierwszy etap przekroczenia wraz z przyczynami. Uwzględnij stan początkowy i wymianę przy pełnej naczepie.

## B-9711 · Czy zdążę po zapasowe piłeczki · TableTennisSpareTrip

Porównaj warianty objazdu przez magazyny mające żądaną klasę piłeczek. Uwzględnij oba odcinki, otwarcie i czas wydania. Spośród powrotów do terminu wybierz najkrótszy dystans, potem najwcześniejszy powrót. Odróżnij brak zapasu od spóźnienia.

## B-9712 · Gdzie zostały liczniki · TableTennisScoreCustody

Odtwórz położenie każdego licznika z manifestu początkowego i przekazań między autem, halami i bazą. Przy niezgodnym nadawcy zwróć indeks pierwszego błędu i ostatni poprawny stan. Rozstrzygaj zdarzenia w tej samej minucie kolejnością wejścia.

## B-9713 · Odbiór uszkodzonych rakietek · TableTennisRepairBatch

Podziel zwroty na partie według warsztatu i rodzaju usterki, w obrębie grupy według czasu zgłoszenia i ID. Zamykaj partię po osiągnięciu limitu sztuk. Zwróć pełne partie i resztę. Wielokrotność limitu nie tworzy pustej partii.

## B-9714 · Kaucje za stoły · TableTennisTableBond

Dla wydanych stołów i zwrotów do chwili rozliczenia policz zwolnioną i zatrzymaną kaucję według kwot z manifestu. Zwrot w chwili rozliczenia uwzględnij, ponowny zwrot odrzuć. Sprawdź zachowanie sumy.

## B-9715 · Kursy na przełomie dnia · TableTennisNightLedger

Pogrupuj opłacone kursy turnieju według hali i doby płatności. Zwróć liczbę kursów, przychód, koszty przypisane do tych kursów i saldo. Pomiń nieopłacone. Płatność dokładnie o północy trafia do kolejnej doby.
