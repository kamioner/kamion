# S61 · Fala 66 · Miód z podlaskich pasiek

Propozycja dla przewozów paletowych. B-4201–4215 zarezerwował codex-game-triage66-s25. Etapy scenariusza są niezależnymi modelami dla kursu zgodnego z CargoFit.Feature.Pallets. Dane wejściowe przekazuje wywołujący. Bez zmian D102–106. Przykładowe parametry WORKING_VALUE. D107 przewiduje próby offline i wspólny odbiór Unity.

## B-4201 · Odbiór z pasiek po drodze (ApiaryPickup)

Dla ustalonej trasy wylicz najwcześniejsze początki obsługi z czasu startu, przejazdów i okien pasiek. Czekaj na otwarcie. Zwróć pierwszy punkt, gdzie koniec obsługi przekracza zamknięcie, oraz spóźnienie. Sprawdź propagację czekania i koniec dokładnie o zamknięciu.

## B-4202 · Dobór beczek do kursu (ApiaryDrumLoad)

Spośród niepodzielnych beczek o znanej tarze i masie netto wybierz podzbiór maksymalizujący netto przy limicie brutto i miejsc (jedna beczka na miejsce). Przy remisie wybierz leksykograficznie najmniejszą posortowaną listę ID. Sprawdź przypadek, gdy najcięższa wyklucza dwie korzystniejsze.

## B-4203 · Kontrola plomb przed wyjazdem (ApiarySeal)

Porównaj manifest beczka–plomba z odczytami. Wymień brakujące beczki, obce, podmienione plomby i plomby widziane na kilku beczkach. Identyczny skan jest obojętny. Sprawdź zamianę dwóch plomb i sprzeczne odczyty jednej beczki.

## B-4204 · Piętrowanie palet ze słoikami (ApiaryStack)

Dla kolumn palet podanych od dołu sprawdź wysokość całkowitą oraz dla każdej palety masę wszystkich palet nad nią względem jej nośności. Wskaż przeciążone ID i nadmiar kg. Sprawdź sumę dwóch obciążeń, równość i zerową nośność na szczycie.

## B-4205 · Rozdzielenie odmian miodu (ApiaryBatchLock)

Przypisz każdą beczkę do jednej partii rozlewu według manifestu. Wskaż partie z więcej niż jedną odmianą, beczki bez przypisania i przypisane do kilku partii. Odrzuć odwołanie do nieistniejącej beczki. Sprawdź tę samą odmianę z różnych pasiek.

## B-4206 · Próby z beczek u odbiorcy (ApiarySample)

Z pomiarów wilgotności w promilach wybierz ostatni na beczkę do chwili odbioru włącznie. Przyjmij tylko wynik nie większy od limitu z umowy. Wyróżnij brak próby, sprzeczne pomiary z tej samej chwili i późniejsze korekty poza oknem. Sprawdź nieuporządkowane dane.

## B-4207 · Rezerwacja rampy rozlewni (ApiaryDock)

Znajdź najwcześniejszą nieprzerwaną lukę na rozładunek od przyjazdu do zamknięcia wśród rezerwacji wielu ramp. Przedziały [od, do), połącz nakładające się blokady osobno na rampę. Sprawdź styk, remis ramp i brak dostatecznie długiej luki.

## B-4208 · Przelewanie do zbiorników (ApiaryDecant)

W kolejności dostawy przelewaj miód w gramach do zbiorników tej samej odmiany, następnie pustych, w każdej grupie według ID. Można dzielić beczkę. Pusty zbiornik przejmuje odmianę. Zwróć przepływy i resztę na beczkę. Sprawdź zachowanie masy i konkurencję dwóch odmian o ostatni zbiornik.

## B-4209 · Kompletowanie serii słoików (ApiaryJarRun)

Z masy dostępnej w gramach, gramatury oraz zapasów szkła, pokrywek i etykiet oblicz liczbę pełnych słoików, resztę każdego zasobu i wszystkie ograniczenia blokujące kolejny słoik. Sprawdź równoczesny brak pokrywek i etykiet oraz resztę jednego grama.

## B-4210 · Pakowanie zamówień sklepów (ApiaryCaseMix)

Realizuj zamówienia w podanej kolejności wyłącznie w całości. Każde wymaga kilku rodzajów kartonów po określonej liczbie słoików danego SKU. Zsumuj powtórzone SKU przed sprawdzeniem stanu. Sprawdź, że brak jednej pozycji zostawia cały zapas dla następnego sklepu.

## B-4211 · Szkło uszkodzone w drodze (ApiaryBreakage)

Z manifestu liczby słoików na karton i zgłoszeń uszkodzeń (ID kartonu, numer miejsca od 1) oblicz liczbę całych kartonów i ocalałych słoików w naruszonych kartonach. Sprawdź podwójny wpis, utratę całego kartonu i miejsce spoza zakresu.

## B-4212 · Częściowy odbiór przez sklep (ApiaryReceipt)

Rozlicz po SKU liczbę wysłaną, przyjętą, zwróconą i nierozliczoną. Z wielu pokwitowań licz każde ID raz, konflikt treści odrzuć. Sprawdź nadmierne potwierdzenie jednego SKU mimo niedoboru innego oraz część dostawy bez pokwitowania.

## B-4213 · Wybór oferty przewozu miodu (ApiaryFreight)

Porównaj oferty dla tego samego kursu według kwoty netto dla przewoźnika. Dla każdej weź większą z gwarancji minimalnej i stawki w groszach za każdy rozpoczęty kg przyjętej masy w g, odejmij koszt dojazdu z danych. Wyklucz oferty poza zakresem masy [min,max]. Sprawdź dodatkowy gram, remis i brak nieujemnego wyniku.

## B-4214 · Kaucje za beczki pasiek (ApiaryDeposit)

Powiąż zwroty po numerze beczki z otwartymi wydaniami. Zwróć zwolnioną i pozostałą kaucję według pasieki po stawce z wydania. Powtórny zwrot nie zwalnia kaucji drugi raz. Sprawdź obcy numer, różne stawki i zwrot przed wydaniem.

## B-4215 · Powrót z pustymi beczkami (ApiaryBackhaul)

Na zadanej trasie po każdym postoju najpierw zdejmij palety pełnych słoików przeznaczone dla punktu, potem dobierz tyle całych palet pustych beczek jednego typu z punktu, ile pozwolą miejsca i kg. Zwróć stan po postoju i pozostawione palety. Sprawdź pełny start, zwolnienie miejsca i ograniczenie masą.
