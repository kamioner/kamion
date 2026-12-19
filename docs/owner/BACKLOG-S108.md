# S108 · Fala 113 · Obsługa wyścigu kolarskiego na Podlasiu

Gracz dowozi wyposażenie przed zamknięciem trasy, zbiera je po etapie i sprawdza wynik kursu. Wszystkie modele korzystają z niezależnych danych i istniejącego Gameplay/CargoFit.cs. D107 przewiduje testy offline i wspólny odbiór Unity.

Czysty C# w Game.Gameplay. Typy pomocnicze zagnieżdżone. Przed obliczeniem wywołaj CargoFit.Check(CargoFit.Feature.Pallets, declared) dla transportu wyposażenia na paletach. Unknown i Incompatible zwracają werdykt bez planu. Nie zmieniaj wejścia. Rozróżnij błędne dane i niewykonalność. Sprawdź odwołania, unikalność definicji, zakresy i przepełnienia. Czas w ciągłych minutach symulacji, przedziały [od, do), masa w g, długość w mm, kwoty w groszach. Zachowaj kolejność zdarzeń. Pozostałe remisy rozstrzygaj po ID ordinal. Parametry z danych scenariusza, przykłady WORKING_VALUE.

D102 obowiązuje w całej fali. PLN, stała cena paliwa z danych, oferty stałego klienta po 3 udanych opłaconych dostawach, jedna firma na profil i raport o północy symulacji. Bez zapisu gry, UI i skórek, ruchu AI, scen, świata, KTL, kierownic i migracji. Integracja z grą osobno.

## B-8901 · Zapasy na bufetach · CycleStageFeedStock

Dla kolejnych bufetów przelicz zapotrzebowanie porcji na pełne kartony o stałej pojemności. Niewydane porcje jadą dalej. Podaj minimalny załadunek i resztę po każdym postoju.

Próba graniczna — Dwa bufety zużywają dokładnie jeden karton.

## B-8902 · Termin ostatniej dostawy · CycleStageWaveDrop

Dla każdej grupy dodaj do minuty startu dane czasy przejazdu kolejnych sektorów. Od najwcześniejszego przyjazdu do bufetu odejmij czas rozstawiania i rozładunku. Podaj najpóźniejszy start rozładunku i grupę ograniczającą plan.

Próba graniczna — Późniejsza grupa dociera pierwsza. Ujemny termin oznacza brak czasu od początku symulacji.

## B-8903 · Przejazd przez zamykaną trasę · CycleStageGateSlot

Połącz nakładające się zamknięcia przejazdu. Od chwili dojazdu znajdź pierwszą lukę na cały manewr i podaj czas oczekiwania. Po ostatnim zamknięciu przejazd jest wolny.

Próba graniczna — Wyjazd dokładnie w chwili zamknięcia jest możliwy.

## B-8904 · Objazd do strefy serwisu · CycleStageDetour

Spośród podanych wariantów dojazdu odrzuć trasy z zamkniętym odcinkiem w chwili wjazdu na ten odcinek. Bez postoju po drodze wybierz najwcześniejszy dojazd, potem najmniejszą sumę opłat. Zwróć ID, czas i koszt.

Próba graniczna — Odcinek otwiera się w trakcie dojazdu do niego.

## B-8905 · Podział skrzyń między auta · CycleStageKitSplit

Podziel uporządkowaną listę niepodzielnych skrzyń jednym cięciem między dwa auta. Każde musi dostać co najmniej jedną. Przy limitach mas wybierz najmniejszą różnicę mas ładunków, potem najwcześniejsze cięcie. Podaj indeks i obie masy.

Próba graniczna — Suma limitów wystarcza, lecz żadne cięcie nie jest możliwe.

## B-8906 · Skrzynie z numerami startowymi · CycleStageBibRun

Porównaj rozłączne zamówione zakresy numerów z zakresami na skrzyniach. Oba końce włącznie. Zwróć scalone przedziały braków, nadwyżek poza zamówieniem i wielokrotnego pokrycia bez rozwijania numerów.

Próba graniczna — Dwa zakresy skrzyń mają wspólny numer końcowy.

## B-8907 · Dostęp do palet przez tylne drzwi · CycleStageRackOrder

Dla jednego rzędu od drzwi i listy postojów policz na każdym postoju obce palety przed najgłębszą wydawaną. Odstaw je raz i przywróć pierwotną kolejność po wydaniu. Zwróć ID odstawionych i liczbę ruchów dodatkowych w obie strony.

Próba graniczna — Jedna paleta blokuje dwie wydawane jednocześnie.

## B-8908 · Zestawy kół dla ekip · CycleStageWheelPairs

Z ewidencji osobnych kół przednich i tylnych utwórz pary według ekipy i identycznego kodu zestawu. Łącz w kolejności ID osobno dla obu stron. Zwróć pary i listę kół bez pary.

Próba graniczna — Zgodne kody u dwóch ekip nie pozwalają mieszać zapasów.

## B-8909 · Obieg radiotelefonów · CycleStageRadioPool

Przydziel radiotelefony na podane przedziały pracy obsługi w kolejności początku i ID zmiany. Po zwrocie dolicz czas ładowania. Przydziel najniższy wolny ID, przy braku sprzętu odnotuj pominiętą zmianę bez przesuwania jej.

Próba graniczna — Ładowanie kończy się dokładnie na początku kolejnej zmiany.

## B-8910 · Przekazanie worków depozytowych · CycleStageBagRelay

Odtwórz dla każdego worka drogę od startu przez auto do mety i odbiorcy. Skan musi wskazywać aktualnego przekazującego i przypisanego odbiorcę końcowego. Zwróć pierwszy odrzucony skan i ostatni poprawny stan.

Próba graniczna — Ponowna próba wydania tego samego worka po odbiorze.

## B-8911 · Zbiórka tablic kierunkowych · CycleStageSignSweep

Porównaj mapę ID tablic i punktów rozstawienia z chronologicznymi skanami odbioru. Oznacz braki, obce ID, błędny punkt i powtórki po poprawnym odbiorze. Tylko poprawny odbiór zamyka pozycję.

Próba graniczna — Skan w złym punkcie poprzedza poprawną zbiórkę.

## B-8912 · Puste skrzynki na powrót · CycleStageCrateNest

Grupuj zwroty według typu. Z wysokości pierwszej skrzynki, dodatniego przyrostu każdej kolejnej i limitu wysokości wylicz minimalną liczbę stosów oraz wysokość ostatniego stosu każdego typu. Pełne stosy twórz najpierw.

Próba graniczna — Pierwsza skrzynka przekracza limit mimo małego przyrostu.

## B-8913 · Odbiór wyposażenia podium · CycleStagePodiumLoad

Dla zadań demontażu z czasami, najwcześniejszymi startami i listami poprzedników wyznacz chwilę gotowości całego ładunku i łańcuch krytyczny przy niezależnych ekipach. Cofaj się przez najpóźniej kończącego poprzednika, dopóki wyznacza start. Odrzuć cykle.

Próba graniczna — Niezależna gałąź kończy się później niż ostatnia pozycja listy.

## B-8914 · Rozliczenie kaucji za pojemniki · CycleStageBottleCredit

Dla wydanych partii z kaucją jednostkową rozlicz kolejne zwroty sztuk sprawnych i uszkodzonych. Obie kategorie zmniejszają stan, tylko sprawne dają zwrot PLN. Podaj zwrot, potrącenie i nadal otwartą kaucję. Odrzuć nadmiarowy zwrot w całości.

Próba graniczna — Suma kilku zwrotów przekracza stan dopiero w ostatnim wpisie.

## B-8915 · Rentowność obsługi etapu · CycleStageMargin

Zsumuj należność podstawową i dodatki za unikalne potwierdzone punkty z cennika. Odejmij opłaty i koszt łącznego zużycia paliwa w ml po stałej cenie w groszach za litr. Zaokrąglij koszt raz do grosza, połówki w górę. Podaj składniki i wynik ze znakiem.

Próba graniczna — Powtórne potwierdzenie nie zwiększa przychodu. Dwa odcinki razem osiągają pół grosza.

