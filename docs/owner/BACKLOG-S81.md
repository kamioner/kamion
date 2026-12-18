# S81 · Fala 86 · Dostawy lodów do sklepów na Podlasiu

Propozycja dla pętli magazyn – sklepy – zwrot pojemników. Kolejność opisuje kurs. Wszystkie karty można realizować równolegle. Integracja z grą wymaga osobnego zadania.

Każdy model działa samodzielnie w Game.Gameplay na własnych danych wejściowych i typach zagnieżdżonych. Jedyna zależność gry to CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared). Przy Unknown lub Incompatible zwróć werdykt bez wykonania operacji. Poza tym użyj biblioteki standardowej. Rozróżnij błędne dane i niewykonalny kurs. Waliduj zakresy, ID oraz przepełnienia. Nie modyfikuj wejść. Remisy rozstrzygaj po ID ordinal. Stosuj całkowite mm, g, Wh, dziesiąte części °C, grosze i minuty symulacji na ciągłej osi, przedziały [od, do). Limity pochodzą z danych gry, przykłady oznacz WORKING_VALUE.

D102 przewiduje PLN, stałą cenę paliwa z danych, nowe oferty klienta po 3 opłaconych dostawach, jedną firmę na profil i raport o północy symulacji. Bez zapisu salda, zmian AI, świata, skórek, KTL, kierownic i przenoszenia danych. D107 wymaga testów offline i zbiorczego odbioru Unity.

## B-6201 · Łączenie zamówień · GelatoOrders

Sumuj kartony tylko dla zgodnego punktu, smaku i okna. Identyczną retransmisję tego samego ID pomiń, sprzeczną odrzuć. Sprawdź dwa okna stykające się końcami.

## B-6202 · Dobór partii · GelatoLots

Dla jednego smaku pobieraj kartony od najwcześniejszej daty końca ważności. Partia musi zachować wymagany zapas minut po dostawie. Równość wystarcza. Przy niedoborze podaj brak bez rezerwacji.

## B-6203 · Warstwy na palecie · GelatoStacks

Wyznacz liczbę pełnych warstw ograniczoną jednocześnie wysokością i masą z tarą. Zwróć przydział kartonów na palety z niepełną ostatnią warstwą, która zajmuje pełną wysokość. Sprawdź brak miejsca na jedną warstwę.

## B-6204 · Gotowość chłodni · GelatoPrecool

Znajdź pierwszy koniec wymaganego ciągłego okresu w zakresie temperatur włącznie. Przedziały pomiarowe są uporządkowane i rozłączne. Luka lub wyjście poza zakres zeruje serię. Sprawdź przerwę tuż przed osiągnięciem celu.

## B-6205 · Rezerwacja rampy · GelatoBay

Znajdź najwcześniejszy wolny termin załadunku po gotowości chłodni w oknie magazynu. Scal nakładające się blokady jednej rampy. Zakończenie dokładnie przy początku blokady jest dozwolone.

## B-6206 · Kolejność rozładunku · GelatoAccess

Dla rzędów palet od drzwi w głąb i kolejności sklepów wskaż pierwszy postój wymagający przestawienia towaru. Wypisz unikalne ID przeszkód w każdym rzędzie. Palety tego samego sklepu nie blokują się wzajemnie.

## B-6207 · Dojazd do sklepów · GelatoStops

Propaguj czas startu przez odcinki, oczekiwanie na otwarcie i obsługę. Wskaż pierwszy punkt, gdzie obsługa kończy się po zamknięciu, i spóźnienie. Sprawdź kurs przez północ bez resetowania minut.

## B-6208 · Czas otwarcia drzwi · GelatoDoors

Przytnij zgłoszenia obu drzwi do postoju i oblicz czas otwarcia dowolnych drzwi jako długość sumy przedziałów. Podaj najdłuższe ciągłe otwarcie. Sprawdź zagnieżdżenie i styk.

## B-6209 · Przekroczenie limitu partii · GelatoExposure

Przytnij rozłączne przedziały temperatury do czasu przewozu każdej partii. Sumuj minuty powyżej jej progu. Powyżej budżetu oznacz do kontroli, przy lukach zwróć brak danych i znane minimum ekspozycji. Sprawdź równość budżetu.

## B-6210 · Zapas energii agregatu · GelatoReserve

Rozlicz kolejne odcinki z odpływem lub ładowaniem w całkowitych Wh na minutę. Ogranicz ładowanie pojemnością. Podaj pierwszą pełną minutę ze stanem poniżej rezerwy i przerwij. Sprawdź dokładne osiągnięcie rezerwy.

## B-6211 · Awaryjny zjazd do magazynu · GelatoReroute

Z kandydatów osiągalnych z zachowaniem rezerwy energii po dojeździe i oczekiwaniu wybierz najwcześniejszy start rozładunku mieszczącego się w oknie. Zużycie obu etapów podane osobno w Wh. Sprawdź remis i brak dostępnych magazynów.

## B-6212 · Częściowy odbiór · GelatoReceipt

Dla każdej pozycji dostawy rozdziel kartony na przyjęte, odmówione z powodem i nierozliczone. Nadmiar lub obca pozycja unieważnia dokument. Sprawdź dwie odmowy jednej pozycji i zachowanie sumy.

## B-6213 · Zwrot pojemników · GelatoReturns

Uzgodnij skany pustych pojemników z listą wydanych według sklepu. Wskaż brakujące, obce, zwrócone w innym punkcie i powtórne skany. Pierwszy skan rozstrzyga, kolejny nie zmienia salda.

## B-6214 · Należność za kurs · GelatoCharge

Wylicz podgląd w groszach z opłaty za obsłużony punkt i stawki za przyjęty karton. Punkt z zerowym odbiorem pomiń. Sprawdź kilka smaków w jednym sklepie i naliczenie opłaty tylko raz.

## B-6215 · Raport zmiany chłodni · GelatoMidnight

Dla wybranej doby zsumuj minuty pracy agregatu z rozłącznych odcinków oraz zaksięgowane w tej dobie wpływy w groszach. Przetnij odcinki na granicach dnia. Sprawdź dwie sąsiednie doby i wpłatę dokładnie o północy.
