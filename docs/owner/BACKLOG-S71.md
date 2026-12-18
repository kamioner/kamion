# S71 · Fala 76 · Wystawa objazdowa na Podlasiu

Propozycja scenariusza od pakowania zbiorów po zwrot do bazy. Wszystkie modele można rozwijać równolegle. Podłączenie do gry wymaga osobnego zadania.

Model Game.Gameplay z typami zagnieżdżonymi. Dla kursu paletowego najpierw sprawdź CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown lub Incompatible zwróć werdykt bez wyniku operacji. To jedyna zależność z gry. Każda karta otrzymuje własne dane wejściowe.

Wszystkie parametry z danych. Przykłady oznacz WORKING_VALUE. Używaj całkowitych mm, g, groszy i minut symulacji na ciągłej osi. Przedziały czasu [od, do), koniec obsługi dozwolony na granicy. Remisy rozstrzygaj po ID ordinal. Zachowaj kolejność zdarzeń i nie modyfikuj wejść. Sprawdź brak ID, powtórzone definicje, zakresy i przepełnienie. Odróżnij błędne dane od niewykonalnego przewozu.

D102 obowiązuje bez zmian. PLN, stała cena paliwa z danych, nowe oferty klienta po 3 opłaconych dostawach, jedna firma na profil, raport o północy symulacji. Bez zapisu salda, integracji UI, AI, świata, KTL, kierownic i migracji. D107 wymaga kompilacji i testów offline oraz przygotowania testów EditMode do zbiorczego odbioru.

## B-5201 · Pakowanie eksponatów · ExhibitCases

Przydziel każdemu eksponatowi najmniejszą wolną skrzynię według objętości wewnętrznej. Zachowaj orientację i kolejność manifestu. Dodaj grubość wyściółki z obu stron każdej osi. Pokaż braki. Sprawdź dokładne dopasowanie i brak jednego mm.

## B-5202 · Ściany ekspozycyjne · ExhibitPanels

Dla każdej prostej ściany odejmij sumę długości połączonych przedziałów otworów. Policz pełne moduły osobno na każdym wolnym odcinku. Zwróć liczbę do przewozu i niewykorzystane długości. Dwie krótkie przerwy nie mieszczą wspólnie modułu.

## B-5203 · Skrzynie z kompletem części · ExhibitPairs

Z manifestu i skanów ustal, które gabloty można zmontować. Każda wymaga własnego zestawu identyfikatorów części. Powtórny skan ma być neutralny. Wypisz braki i obce części. Odrzuć przypisanie jednej części do dwóch gablot.

## B-5204 · Wjazd przez drzwi sali · ExhibitDoor

Sprawdź każdą skrzynię na ciągu prostych przejść o podanej szerokości i wysokości. Dopuść obrót podstawy o ćwierć obrotu tylko przed pierwszym przejściem. Preferuj ustawienie pierwotne. Zwróć pierwszą przeszkodę dla każdego odrzuconego wariantu. Sprawdź luz po obu bokach.

## B-5205 · Kursy windy towarowej · ExhibitLift

Podziel kolejkę skrzyń bez wyprzedzania na maksymalne kolejne partie według masy i miejsc. Wlicz masę operatora w każdy kurs. Podaj skład i czas z powrotami poza ostatnim kursem. Pojedyncza zbyt ciężka skrzynia blokuje plan.

## B-5206 · Nacisk na dolne skrzynie · ExhibitStacks

Dla każdej kolumny od dołu do góry policz masę ponad każdą skrzynią i margines do jej indywidualnego limitu. Wskaż wszystkie przeciążenia. Sprawdź zero na szczycie i przekroczenie wyłącznie przez łączną masę kilku warstw.

## B-5207 · Obecność opiekuna zbiorów · ExhibitEscort

Znajdź najwcześniejszy pełny termin przekazania po przyjeździe w godzinach pracy sali z jednym opiekunem przez cały czas. Scal stykające się dyżury tej samej osoby. Zmiana osoby w połowie nie wystarcza. Podaj oczekiwanie i ID.

## B-5208 · Kontrola plomb na trasie · ExhibitSeal

Śledź plombę każdej skrzyni od wydania przez kontrole i autoryzowane wymiany po odbiór. Wymiana wymaga zgodności starego numeru i niewykorzystanego nowego. Zachowaj pierwszy incydent nawet po poprawnym późniejszym odczycie. Brak odbioru oznacz jako otwarty.

## B-5209 · Czas poza klimatyzowanym magazynem · ExhibitClimate

Z par wydań i przyjęć sumuj minuty ekspozycji każdej skrzyni do chwili kontroli. Otwarte wydanie licz do kontroli. Podaj pozostały limit i pierwszą minutę przekroczenia. Sprawdź równość z limitem i podwójne wydanie.

## B-5210 · Kolejność odwiedzin sal · ExhibitCircuit

Porównaj podane warianty trasy z bazy do bazy. Każda sala musi wystąpić raz. Użyj skierowanych czasów przejazdu, okien obsługi i oczekiwania. Wybierz najwcześniejszy powrót, wypisz powód odrzucenia pozostałych niewykonalnych tras. Sprawdź brak odcinka powrotnego.

## B-5211 · Zwrot pustych stojaków · ExhibitTrays

Po każdym rozładunku odejmij miejsca wydanych palet i doładuj wszystkie oczekujące stojaki. Stojaki tego samego typu można zagnieżdżać do limitu na miejsce także między postojami. Podaj zajętość i pierwszy postój bez miejsca. Sprawdź dopełnienie rozpoczętej grupy.

## B-5212 · Wypożyczone gabloty · ExhibitLoan

Rozlicz wydania i częściowe zwroty według sali i typu gabloty. Oblicz zaległe sztuki i sztukominuty po terminie do chwili rozliczenia dla każdej partii FIFO według wydania. Sprawdź zwrot dokładnie w terminie i zwrot przekraczający stan.

## B-5213 · Awaryjna wymiana reflektorów · ExhibitSwap

Przydziel zgłoszeniom w kolejności wejścia zgodne zapasowe reflektory według złącza i przedziału mocy w watach. Wybierz najmniejszą bezwzględną różnicę od mocy docelowej. Zużyj zapas tylko raz. Sprawdź remis i brak zgodnego złącza.

## B-5214 · Koszt postoju przy sali · ExhibitDelay

Scal nakładające się okresy oczekiwania w obrębie wizyty. Odejmij darmowe minuty raz na wizytę, nalicz rozpoczęte bloki według taryfy i zastosuj limit kwotowy wizyty. Zwróć specyfikację i sumę. Sprawdź dokładnie pełny blok i minutę ponad.

## B-5215 · Powrót wystawy do bazy · ExhibitCloseout

Porównaj oryginalny spis skrzyń z protokołami końcowymi sal i bazy. Rozdziel zwrócone, pozostawione, bez odczytu i sprzeczne lokalizacje. Obce numery raportuj osobno. Powtórzenie w jednej lokalizacji nie tworzy konfliktu. Zamknięcie tylko przy pełnym zgodnym zwrocie bez obcych.

