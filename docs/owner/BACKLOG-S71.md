# S71 · Fala 76 · Turnieje szachowe na Podlasiu

Propozycja scenariusza od pakowania szachownic po zwrot do bazy. Wszystkie modele można rozwijać równolegle. Podłączenie do gry wymaga osobnego zadania.

Model Game.Gameplay z typami zagnieżdżonymi. Dla kursu paletowego najpierw sprawdź CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown lub Incompatible zwróć werdykt bez wyniku operacji. To jedyna zależność z gry. Każda karta otrzymuje własne dane wejściowe.

Wszystkie parametry z danych. Przykłady oznacz WORKING_VALUE. Używaj całkowitych mm, g, groszy i minut symulacji na ciągłej osi. Przedziały czasu [od, do), koniec obsługi dozwolony na granicy. Remisy rozstrzygaj po ID ordinal. Zachowaj kolejność zdarzeń i nie modyfikuj wejść. Sprawdź brak ID, powtórzone definicje, zakresy i przepełnienie. Odróżnij błędne dane od niewykonalnego przewozu.

D102 obowiązuje bez zmian. PLN, stała cena paliwa z danych, nowe oferty klienta po 3 opłaconych dostawach, jedna firma na profil, raport o północy symulacji. Bez zapisu salda, integracji UI, AI, świata, KTL, kierownic i migracji. D107 wymaga kompilacji i testów offline oraz przygotowania testów EditMode do zbiorczego odbioru.

## B-5201 · Obsada sal · ChessBoards

Z liczby graczy w każdej niełączonej grupie wyznacz liczbę par i pauzujących. Dodaj wskazaną rezerwę stanowisk raz na salę. Wykaż różnicę względem liczby dostarczonych plansz. Dwie grupy nieparzyste nie tworzą dodatkowej pary.

## B-5202 · Palety figur · ChessSets

Według receptury kompletu osobno dla każdego koloru i rodzaju figur wyznacz liczbę pełnych zestawów, resztę i braki do zamówienia. Sprawdź brak jednego pionka i nadmiar figur drugiego koloru.

## B-5203 · Zegary do rund · ChessClocks

Przydziel zegary w kolejności stanowisk według wymaganego trybu i czasu pracy do końca sesji. Wybierz najmniejszy wystarczający zapas minut, nie używaj zegara dwukrotnie. Sprawdź dokładny czas i nieobsługiwany tryb.

## B-5204 · Druki do zapisu partii · ChessSheets

Z liczby aktywnych graczy w kolejnych rundach policz druki jednorazowe według języka. Odejmij stany sali i zaokrąglij niedobór do pełnych ryz dopiero po sumowaniu rund. Nie kompensuj braków innym językiem.

## B-5205 · Składane stoły · ChessTables

Policz ile plansz o zadanym rozmiarze i odstępach mieści się w jednym rzędzie na każdym stole z uwzględnieniem głębokości i marginesów. Wybierz najmniej stołów do przewozu według malejącej pojemności. Sprawdź brak odstępu po ostatniej planszy.

## B-5206 · Stanowiska transmisji · ChessBroadcast

Wyznacz najkrótszy dostępny przewód dla każdego stanowiska według sumy odcinków koryta i zapasu na obu końcach. Obsłuż najdłuższe trasy najpierw, bez łączenia przewodów. Pokaż braki przy dwóch krótszych przewodach.

## B-5207 · Skrzynie sekcji · ChessCrates

Pakuj zestawy w kolejności listy do bieżącej skrzyni do limitu masy z tarą lub przegród. Zmiana sekcji wymusza zamknięcie skrzyni. Podaj manifest i wolne przegrody. Sprawdź pojedynczy zbyt ciężki zestaw.

## B-5208 · Sprzęt między rundami · ChessRounds

Dla jednej puli plansz policz szczyt równoczesnych rezerwacji i pierwszy niedobór z uwzględnieniem czasu pakowania po rundzie. Zwolnienia obsłuż przed wydaniami w tej samej minucie. Sprawdź styk po pakowaniu.

## B-5209 · Dowóz z poprzedniej sali · ChessRelay

Dla każdej oferty przewozu policz czas od końca rundy przez składanie, załadunek, jazdę i montaż. Spośród ofert gotowych przed startem lub dokładnie na start wybierz najtańszą w groszach. Pokaż spóźnienia pozostałych.

## B-5210 · Zmiana sali po losowaniu · ChessDraw

Porównaj przydziały numerowanych stanowisk do sal przed i po losowaniu. Wypisz tylko przenosiny, nowe wydania i zwroty, grupując po źródle i celu. Sprawdź zamianę dwóch stanowisk mimo zerowego bilansu sal.

## B-5211 · Pilna wymiana zegara · ChessSpares

Symuluj zgłoszenia i zwroty sprawnych zegarów zastępczych. Przy braku zapasu kolejkuj według czasu zgłoszenia i ID. Zwrot kieruj do pierwszego oczekującego. Podaj czas czekania i otwarte zgłoszenia. Odrzuć drugi zwrot bez wydania.

## B-5212 · Numeracja pakietów · ChessLabels

Porównaj wymagane domknięte zakresy numerów plansz według sekcji z etykietami skrzyń. Wypisz luki, nakładki i numery poza zakresem jako przedziały bez rozwijania każdego numeru. Sprawdź wspólny koniec i sąsiadujące zakresy.

## B-5213 · Puchary dla kategorii · ChessTrophies

Według listy miejsc i kategorii skompletuj paczki nagród ze skanów. Rozdziel braki, niewłaściwe kategorie i nadmiarowe sztuki. Ponowny skan tego samego ID nie zwiększa stanu. Sprawdź identyczne miejsce w różnych kategoriach.

## B-5214 · Najem szachownic elektronicznych · ChessRent

Dla każdego numeru seryjnego zsumuj minuty najmu w rozłącznych sesjach, odejmij darmową pulę raz i nalicz rozpoczęte bloki do limitu kwoty na urządzenie. Zwróć rozbicie w groszach. Sprawdź granicę bloku i nakładające się sesje.

## B-5215 · Rozliczenie skrzyń klubowych · ChessReturns

Porównaj manifesty klubów z końcowymi skanami w bazie. Wypisz zestawy zwrócone właścicielowi, obce w skrzyni, brakujące i widziane w wielu skrzyniach. Powtórzenie w jednej skrzyni jest neutralne. Sprawdź wzajemną podmianę klubów.
