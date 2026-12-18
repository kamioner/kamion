# S72 · Fala 77 · Dostawy do pracowni tkackich na Podlasiu

Propozycja scenariusza od kompletowania krosien po odbiór tkanin. Każda karta przyjmuje niezależne dane. Podłączenie modeli do pętli gry pozostaje osobnym zadaniem.

Czysty C# w Game.Gameplay, typy pomocnicze zagnieżdżone. Przed operacją dla przewozu paletowego wywołaj CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown lub Incompatible zwróć werdykt bez wyniku operacji. To jedyna zależność z gry.

Parametry z danych, przykłady WORKING_VALUE. Używaj liczb całkowitych, czasu symulacji w minutach bez zawijania i przedziałów [od, do). Remisy po ID ordinal, zdarzenia w kolejności wejścia. Nie zmieniaj wejść. Sprawdź identyfikatory, unikalność definicji, zakresy i przepełnienie. Rozróżnij błędne dane i niewykonalne zlecenie.

D102 obowiązuje bez zmian. PLN, stała cena paliwa z danych, nowe oferty klienta po 3 opłaconych dostawach, jedna firma na profil, raport o północy symulacji. Bez zapisu salda, UI, AI, świata, KTL, kierownic i migracji. D107 przewiduje testy offline oraz zbiorczy odbiór Unity.

## B-5301 · Komplety krosien · LoomKits

Porównaj manifest skrzyń z wykazem części dla każdego krosna. Wskaż braki i nadwyżki według numeru zestawu. Identyczna część z innego zestawu nie uzupełnia braku.

## B-5302 · Wjazd do pracowni · LoomGate

Sprawdź przejście palety ze skrzynią przez kolejne prostokątne otwory przy stałej orientacji. Dodaj luz po obu stronach i u góry. Dopuść obrót podstawy przed wejściem, jeśli dozwolony. Zwróć wykonalne orientacje lub pierwszą przeszkodę dla każdej. Styk po doliczeniu luzu przechodzi.

## B-5303 · Stelaż na wały · LoomRack

Przydziel pojedyncze wały od najdłuższego do najkrótszego do najkrótszej wolnej podpory mieszczącej wał. Jedna podpora na wał. Zwróć przydział i listę niewysłanych sztuk. Przetestuj remis długości oraz brak wolnego miejsca mimo wystarczającej sumy długości.

## B-5304 · Jedna partia barwnika · LoomYarn

Wybierz dla danego koloru jedną partię pełnych motków pokrywającą zamówienie w gramach. W obrębie partii motki ważą tyle samo. Minimalizuj nadwyżkę masy wysyłanych motków, następnie ich liczbę. Pokaż niedobór najlepszej partii, gdy wystarczyłoby dopiero połączenie dwóch.

## B-5305 · Osnowa bez łączeń · LoomWarp

Dla jednakowych odcinków osnowy policz uzysk z każdej szpuli po odjęciu martwego końca raz na szpulę. Zwróć resztki i niedobór odcinków względem zamówienia. Dwie krótkie resztki nie dają pełnego odcinka.

## B-5306 · Skrzynie zwrotne · LoomCrates

Odtwórz obieg oznaczonych skrzyń z wydań, zwrotów i ponownych wydań. Wskaż posiadacza każdej skrzyni i pierwszy błędny ruch bez zmiany wcześniejszego stanu. Sprawdź zwrot przez obcą pracownię i podwójne wydanie.

## B-5307 · Nacisk na opakowania · LoomStack

Sprawdź zadany stos od góry. Porównaj masę wszystkich wyższych paczek z limitem każdej paczki, pomijając jej masę własną. Podaj przekroczenia i masę całkowitą z paletą. Sprawdź równość z limitem i przeciążenie dolnej paczki dopiero przez sumę.

## B-5308 · Dostęp do palet · LoomStops

Dla rzędów podanych od drzwi i ustalonej kolejności rozładunku wykryj palety blokujące wcześniejszy odbiór w tym samym rzędzie. Podaj pary blokująca–zablokowana. Wspólny przystanek i sąsiedni rząd nie blokują.

## B-5309 · Okno rozładunku · LoomDock

Od chwili przyjazdu znajdź najwcześniejszy ciągły czas na zdjęcie krosna w przecięciu dostępności rampy i ekipy. Scal stykające się okna tego samego zasobu. Podaj oczekiwanie. Sprawdź lukę w środku i zakończenie dokładnie na granicy.

## B-5310 · Dowóz przed warsztatami · LoomRelay

Przejdź zadane odcinki trasy z czasem jazdy, otwarciem pracowni, czasem obsługi i początkiem zajęć. Raportuj oczekiwanie i spóźnienie ukończenia na każdym postoju. Kontynuuj po spóźnieniu. Sprawdź przejazd przez północ i zniwelowanie opóźnienia przez późne otwarcie.

## B-5311 · Odbiór tkaniny · LoomRolls

Z długości belki odejmij sumę unii wad na osi mm. Zwróć najdłuższy ciągły odcinek bez wad, przy remisie najwcześniejszy, oraz decyzję odbioru dla wymaganej długości. Sprawdź wady zagnieżdżone, całą belkę wadliwą i wadę poza zakresem.

## B-5312 · Pomyłka przy dostawie · LoomLabels

Porównaj oczekiwane pracownie dla oznaczonych bel z faktycznymi skanami odbioru. Rozdziel braki, obce bele, błędne adresy i powtórne skany. Pierwszy skan ustala miejsce. Zamiana dwóch bel daje dwie pomyłki mimo zgodnej liczby sztuk.

## B-5313 · Miejsce na kurs powrotny · LoomPickup

Symuluj liczbę miejsc paletowych i masę po każdym rozładunku i odbiorze. Na postoju najpierw zdejmij dostawy, potem dołóż zwroty. Podaj pierwszy przekroczony limit lub oba oraz szczyty obciążenia. Sprawdź wymianę przy pełnej naczepie i próbę zdjęcia nieobecnej palety.

## B-5314 · Kaucje za stelaże · LoomDeposit

Wylicz otwarte kaucje z wydań i zwrotów według ID stelaża. Użyj stawki z chwili wydania również po zmianie cennika. Rozdziel zwolnione i pozostałe grosze per pracownia. Sprawdź ponowne wydanie po nowej cenie i odrzuć drugi zwrot.

## B-5315 · Podział kosztu kursu · LoomFreight

Rozdziel podany koszt w groszach proporcjonalnie do sumy gramów razy metry przejechane przez ładunki każdej pracowni. Zaokrąglij w dół i rozdaj pozostałe grosze według malejącej reszty ułamkowej. Sprawdź remis, zgodność sumy, zerowy udział i brak podstawy podziału.
