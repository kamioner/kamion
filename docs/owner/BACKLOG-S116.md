# S116 · Fala 121 · Dostawy na ligę kręgli na Podlasiu

Propozycja. Gracz wybiera wyposażenie dla kręgielni, planuje kurs z magazynu i rozlicza zwroty po zawodach. Każdy model przyjmuje pełne dane scenariusza niezależnie od innych kart. Podłączenie do gry wymaga osobnego odbioru.

Czysty C# w Game.Gameplay, typy pomocnicze zagnieżdżone. Jedyna zależność poza biblioteką standardową to game/Assets/_Project/Gameplay/CargoFit.cs do odczytu. Przed obliczeniem dla kursu paletowego wywołaj CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown i Incompatible zwróć werdykt bez wyniku. Nie zmieniaj wejścia. Rozróżnij błędne dane i niewykonalność. Sprawdź identyfikatory, odwołania, zakresy i przepełnienia. Zachowaj kolejność zdarzeń, pozostałe remisy rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i ciągłe całkowite minuty symulacji z oknami [od, do). Parametry fikcyjnego scenariusza z danych, przykłady WORKING_VALUE.

D102 przewiduje PLN, stałą cenę paliwa z ustawień, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedną firmę na profil i raport o północy symulacji. Bez zmian UI, skórek, ruchu AI, scen, świata, KTL, kierownic i zapisu gry. D107 przewiduje testy offline i zbiorczy odbiór Unity.

## B-9701 · Komplety kręgli na tory · BowlingPinSets

Zlicz sprawne kręgle według modelu. Z liczebności kompletu i zamówień torów wyznacz pełne zestawy, luźne sztuki i brakujące sztuki na model. Nie mieszaj modeli nawet przy niedoborze jednej sztuki.

## B-9702 · Kule na stojakach · BowlingBallRack

Przydziel kule od najcięższej do wolnych gniazd o najmniejszym wystarczającym limicie masy. Zwróć pary ID i niewysłane kule. Masa równa limitowi pasuje.

## B-9703 · Buty dla wypożyczalni · BowlingShoePairs

Połącz lewe i prawe buty tego samego rozmiaru i serii według ID. Zwróć pary oraz osierocone sztuki. Dwa lewe buty nie tworzą pary.

## B-9704 · Segmenty rozbiegu · BowlingLanePanels

Dla toru sprawdź dostawę numerowanych paneli od pierwszego do ostatniego wymaganego numeru. Zwróć zwarte zakresy luk i powtórzone numery różnych sztuk. Sprawdź lukę na końcu.

## B-9705 · Pasy do podajników · BowlingReturnBelts

Dopasuj dostępne pasy do zgłoszeń serwisowych według zgodnych modeli z tabeli. Maksymalizuj liczbę obsłużonych zgłoszeń przez ścieżki powiększające w kolejności ID. Sprawdź przypadek wymagający zmiany wcześniejszego przydziału.

## B-9706 · Nacisk na skrzynie · BowlingCrateStack

Dla stosu od dołu do góry policz masę nad każdą skrzynią i zapas do jej limitu. Wskaż wszystkie przeciążenia. Nie wliczaj masy własnej skrzyni do jej nacisku z góry.

## B-9707 · Wybór rampy kręgielni · BowlingDockChoice

Dla przyjazdu i czasu obsługi znajdź najwcześniejszą wolną lukę w godzinach pracy każdej rampy po odjęciu rezerwacji. Zwróć najlepszą rampę i oczekiwanie albo odmowę. Styk z rezerwacją jest dozwolony.

## B-9708 · Otwarcie torów przed meczem · BowlingLaneDeadline

Wyznacz dla każdego toru czas gotowości z najpóźniejszego przyjazdu wymaganych palet i czasu montażu. Zwróć zapas do meczu lub listę braków. Jedna spóźniona wspólna paleta wpływa na wszystkie korzystające tory.

## B-9709 · Dostęp do palet od tyłu · BowlingRearAccess

Dla niezależnych rzędów od drzwi i kolejności hal wskaż na każdym postoju palety, które trzeba chwilowo wyjąć, by dostać się do dostawy. Usuń dostarczone, odtwórz kolejność reszty. Wspólną przeszkodę licz raz na postój.

## B-9710 · Wymiana stojaków · BowlingSwapLoad

Na każdym postoju najpierw zdejmij wskazane stojaki, potem załaduj zwroty. Śledź masę i miejsca paletowe, zwróć szczyty oraz pierwszy etap przekroczenia wraz z przyczynami. Uwzględnij stan początkowy i wymianę przy pełnej naczepie.

## B-9711 · Czy zdążę po zapasową kulę · BowlingSpareTrip

Porównaj warianty objazdu przez magazyny mające żądany model. Uwzględnij oba odcinki, otwarcie i czas wydania. Spośród powrotów do terminu wybierz najkrótszy dystans, potem najwcześniejszy powrót. Odróżnij brak zapasu od spóźnienia.

## B-9712 · Gdzie zostały kufry · BowlingCaseCustody

Odtwórz położenie każdego kufra z manifestu początkowego i przekazań między autem, halami i bazą. Przy niezgodnym nadawcy zwróć indeks pierwszego błędu i ostatni poprawny stan. Rozstrzygaj zdarzenia w tej samej minucie kolejnością wejścia.

## B-9713 · Odbiór uszkodzonych kul · BowlingRepairBatch

Podziel zwroty na partie według warsztatu i rodzaju usterki, w obrębie grupy według czasu zgłoszenia i ID. Zamykaj partię po osiągnięciu limitu sztuk. Zwróć pełne partie i resztę. Wielokrotność limitu nie tworzy pustej partii.

## B-9714 · Kaucje za stojaki · BowlingDeposit

Dla wydanych stojaków i zwrotów do chwili rozliczenia policz zwolnioną i zatrzymaną kaucję według kwot z manifestu. Zwrot w chwili rozliczenia uwzględnij, ponowny zwrot odrzuć. Sprawdź zachowanie sumy.

## B-9715 · Kursy na przełomie dnia · BowlingNightLedger

Pogrupuj opłacone kursy ligi według hali i doby płatności. Zwróć liczbę kursów, przychód, koszty przypisane do tych kursów i saldo. Pomiń nieopłacone. Płatność dokładnie o północy trafia do kolejnej doby.
