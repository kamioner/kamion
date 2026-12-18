# S82 · Fala 87 · Zwrot składanych skrzynek na Podlasiu

Propozycja kursu powrotnego po zaopatrzeniu sklepów. Kierowca odbiera puste skrzynki i przekazuje je myjni. Każda karta działa samodzielnie. Podłączenie do gry wymaga osobnego zadania.

Model Game.Gameplay.MODEL ma być czystym C# z własnymi typami zagnieżdżonymi. Dla kursu paletowego wywołaj CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown lub Incompatible zwróć werdykt bez wyniku operacji. Poza CargoFit używaj tylko biblioteki standardowej. Przyjmij komplet danych jako argumenty, bez odwołań do innych kart. Nie zmieniaj wejścia. Rozróżnij błędne dane i niewykonalność. Waliduj ID, powielone definicje, zakresy i przepełnienia. Remisy bez podanej kolejności rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i minuty symulacji, przedziały [od, do). Parametry z danych, przykłady WORKING_VALUE.

D102 zachowuje PLN, stałą cenę paliwa z danych, oferty stałego klienta po 3 opłaconych dostawach, jedną firmę na profil i raport o północy symulacji. Bez zapisu stanu gry, zmian UI, AI, KTL, świata i kierownic. D107 przewiduje testy offline oraz zbiorczy odbiór Unity.

## B-6301 · Ile pustych skrzynek odebrać · FoldCrateDemand

Dla każdej filii i typu od stanu pustych odejmij rezerwę na lokalne pakowanie i już potwierdzone odbiory. Zwróć nadwyżkę i osobno niedobór. Sprawdź równowagę i brak kompensacji między filiami.

## B-6302 · Kontrola zawiasów · FoldCrateHinges

Dla każdego wymaganego zawiasu wybierz ostatni pomiar do chwili odbioru. Awaria blokuje składanie, brak pomiaru wymaga kontroli, wszystkie sprawne pozwalają złożyć skrzynkę. Sprawdź naprawę po odbiorze i sprzeczne wpisy w tej samej minucie.

## B-6303 · Wysokość złożonego stosu · FoldCrateNesting

Oblicz maksymalną liczbę pustych skrzynek na podstawie przy zadanym prześwicie. Pierwsza ma wysokość pełnej złożonej sztuki, kolejne dodają tylko skok. Uwzględnij pokrywę i limit producenta. Sprawdź dokładne dopasowanie i brak miejsca na pierwszą.

## B-6304 · Przekładki między seriami · FoldCrateAdapters

Przejdź stos od dołu i dobieraj przekładkę według uporządkowanej pary serii z tabeli. Rozróżnij styk bezpośredni, brak reguły i wyczerpanie zapasu. Wskaż pierwszy niemożliwy styk. Sprawdź odwróconą parę i ostatnią dostępną sztukę.

## B-6305 · Długość taśmy na wiązki · FoldCrateBands

Dla kolejnych wiązek wylicz obwody pionowych opasań w obu kierunkach z zakładką na każde cięcie. Pobieraj z pierwszej wystarczającej rolki według kolejności wejścia, bez łączenia końcówek. Zwróć resztki i pierwsze brakujące cięcie. Sprawdź sumę wystarczającą tylko po sklejeniu.

## B-6306 · Odbiór po rozładunku · FoldCratePickupLimit

Po każdym rozładunku zdejmij masę wydanych pełnych skrzynek i dobierz maksymalny prefiks oferowanych niepodzielnych wiązek pustych do limitu ładowności. Zwróć masę i pozostawione ID na każdym postoju. Sprawdź zbyt ciężką pierwszą wiązkę i rozładunek ponad stan.

## B-6307 · Oddzielenie brudnych zwrotów · FoldCrateCleanBay

Dla zadanych przedziałów zajęcia komór przez czyste i brudne partie wykryj najwcześniejszy wspólny pobyt w tej samej komorze. Zwróć parę partii i czas konfliktu. Sprawdź styk przedziałów oraz jednoczesny przewóz w oddzielnych komorach.

## B-6308 · Odbiór bez obsługi · FoldCrateLocker

Na osi zdarzeń skrytki zwrotnej rozlicz dołożenia i odbiory wiązek według liczby miejsc. W tej samej minucie realizuj odbiory przed dołożeniami. Wskaż pierwszy brak miejsca albo odbiór nieobecnej wiązki. Sprawdź zwolnienie ostatniego miejsca w chwili dostawy.

## B-6309 · Okno przyjęcia w myjni · FoldCrateWashSlot

Wyznacz najwcześniejszy nieprzerwany termin dla całej partii po przyjeździe, z czasem przygotowania i cyklami zaokrąglonymi w górę według pojemności. Odejmij przerwy od okien pracy. Sprawdź częściowy ostatni cykl i koniec dokładnie na początku przerwy.

## B-6310 · Rozdzielenie partii w myjni · FoldCrateBatchTrace

Rozdziel kolejkę partii FIFO na cykle o zadanej pojemności, zachowując pochodzenie każdej części. Zmiana programu zamyka cykl, nawet niepełny. Zwróć skład i wolne miejsca. Sprawdź jedną partię w kilku cyklach i zachowanie sumy sztuk.

## B-6311 · Protokół odrzutów · FoldCrateRejects

Połącz listy odrzutów z kontroli dna, ścian i zamków po numerach skrzynek. Zwróć wszystkie przyczyny na sztukę, liczbę unikalnych odrzutów i listę przyjętych. Sprawdź podwójny odczyt tej samej wady oraz numer spoza dostawy.

## B-6312 · Gotowość po suszeniu · FoldCrateDryRelease

Dla każdej partii licz wymagany czas suszenia od ostatniego zakończonego mycia do chwili kontroli, pomijając sumę okresów postoju suszarni. Zwróć pozostałe minuty i gotowość. Sprawdź nakładające się przestoje, ponowne mycie i brak historii.

## B-6313 · Zwrot kaucji za skrzynki · FoldCrateDeposit

Powiąż przyjęte numery z otwartymi kaucjami klienta według pierwotnych kwot w groszach. Zwróć propozycję zwrotu i powody pominięcia. Sprawdź ponowny skan, zamkniętą kaucję i cudzy numer. Nie księguj.

## B-6314 · Zaległe skrzynki u odbiorcy · FoldCrateAging

Na wskazaną minutę odtwórz otwarte wypożyczenia z wydania, terminu i opcjonalnego zwrotu. Grupuj po kliencie, podaj liczbę przeterminowanych i najdłuższe opóźnienie. Sprawdź dokładny termin, przyszły zwrot i ponowne wydanie po zwrocie.

## B-6315 · Bilans obiegu o północy · FoldCrateMidnight

Z początkowych stanów lokalizacji i transferów między nimi w dobie symulacji wyprowadź stany zamknięcia według typu. Kontroluj ujemny stan po każdym ruchu i zachowanie sumy. W tej samej minucie stosuj kolejność dziennika. Sprawdź ruch tuż przed północą i dokładnie na granicy następnej doby.

