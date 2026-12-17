# S58 · Fala 63 · Jabłka z podlaskich sadów

Propozycja scenariusza od zbioru do zwrotu skrzyniopalet. B-3901–3915 zarezerwowane przez codex-game-triage63-s25. Każda decyzja korzysta z osobnych danych kursu i CargoFit.Check dla Pallets z main a7e8a8be90. Kolejność opisuje rozgrywkę, wszystkie modele można wykonać równolegle. Bez zmian D102–106. Parametry próbne WORKING_VALUE. D107 przewiduje testy offline i zbiorczy odbiór Unity.

## B-3901 · Odbiór z kwater sadu (OrchardHarvestPickup)

Z dziennych zbiorów w kg odejmij wcześniejsze odbiory osobno dla każdej kwatery. Wskaż kwatery z co najmniej jedną pełną skrzyniopaletą według pojemności z danych i resztę kg. Nadmierny odbiór zgłoś z ID kwatery.

## B-3902 · Zamówienie jednej odmiany (OrchardVarietyOrder)

Z niepodzielnych partii żądanej odmiany wybierz jedną pokrywającą zamówienie z najmniejszą nadwyżką kg. Sprawdź dokładne pokrycie i dwie zbyt małe partie, których nie wolno połączyć.

## B-3903 · Kaliber dla sortowni (OrchardSizeBands)

Rozdziel liczności owoców z histogramu średnic w mm do przedziałów [od, do). Zlicz poza klasami, odrzuć nakładanie przedziałów. Sprawdź wspólną granicę i zachowanie sumy.

## B-3904 · Próba jakościowa odbiorcy (OrchardLotSample)

Z liczby zbadanych i uszkodzonych jabłek oraz dopuszczalnego udziału w promilach określ przyjęcie partii deserowej. Porównuj bez zaokrąglania. Równość przechodzi, pusta próba daje brak oceny, licznik ponad próbę to błąd.

## B-3905 · Przekierowanie do tłoczni (OrchardPressDiversion)

Dla odrzuconej partii wybierz otwartą tłocznię przyjmującą odmianę i cały tonaż w kg. Maksymalizuj przychód po odjęciu podanego kosztu dojazdu. Zwróć brak opłacalnej trasy przy ujemnych wynikach, sprawdź wynik zerowy.

## B-3906 · Tara mieszanych skrzyń (OrchardBinTare)

Od masy brutto ładunku odejmij sumę tar różnych typów skrzyń według liczności. Nieznana tara blokuje wycenę masy netto. Sprawdź puste skrzynie oraz brutto poniżej tary.

## B-3907 · Wymiana skrzyń u sadownika (OrchardBinExchange)

Rozlicz po typie dług przewoźnika w pustych skrzyniach po odbiorze pełnych i wydaniu pustych. Nadwyżkę wydanych pokaż jako kredyt u sadownika. Sprawdź zmianę znaku i brak kompensacji między typami.

## B-3908 · Kolejność odbioru zbiorów (OrchardHarvestDeadline)

Dla każdej gotowej partii policz zapas minut do terminu przyjęcia po doliczeniu dojazdu, załadunku i drogi do sortowni. Wybierz najmniejszy nieujemny zapas. Sprawdź dostawę dokładnie na czas i pominięcie partii jeszcze niezebranej.

## B-3909 · Dwa ważenia na skupie (OrchardWeighTickets)

Połącz ważenia wjazdowe i wyjazdowe według kursu i pojazdu niezależnie od kolejności danych. Wylicz masę wyładunku. Wyróżnij brak pary, podwójny wjazd, wyjazd przed wjazdem i wzrost masy.

## B-3910 · Kolejka do wywrotnicy skrzyń (OrchardSortingQueue)

Dla jednego stanowiska wyznacz rozpoczęcie i koniec obsługi kursów w kolejności przyjazdu od podanej dostępności stanowiska. Czas obsługi to przygotowanie oraz czas na skrzynię. Sprawdź remis, postój bez kolejki i ciągłość przy zmianie doby.

## B-3911 · Rezerwacja komory dla odmiany (OrchardColdStore)

Wybierz pojedynczą komorę pustą lub z tą samą odmianą, minimalizując liczbę wolnych miejsc po odjęciu zajętych, zarezerwowanych i nowej dostawy. Sprawdź pełną rezerwację i brak miejsca mimo wystarczającej sumy w różnych komorach.

## B-3912 · Rozliczenie masy po sortowaniu (OrchardGradeSplit)

Porównaj masę netto partii z sumą mas deserowych, przemysłowych i odpadu. Zwróć podpisaną różnicę netto minus suma i zgodność w granicach tolerancji w gramach. Sprawdź obie granice oraz nadmiar o gram.

## B-3913 · Podział zapłaty za wspólny kurs (OrchardSupplierShare)

Rozdziel podaną kwotę w groszach proporcjonalnie do przyjętych kg od sadowników metodą największych reszt. Sprawdź remis reszt, zerową masę jednego dostawcy, brak podstawy podziału i dokładną sumę groszy.

## B-3914 · Wycofanie partii z dostaw (OrchardRecallTrace)

Z relacji partia–skrzynia oraz skrzynia–odbiorca dla jednego kursu zwróć unikalnych odbiorców wskazanej partii i skrzynie bez potwierdzenia odbioru. Sprawdź powtórzony skan, obcą partię i nieznany numer partii.

## B-3915 · Powrót po puste skrzynie (OrchardReturnSweep)

W kolejności punktów powrotu zabieraj całe puste skrzynie do limitu miejsc i masy. Zwróć odbiór i pozostałość na punkt. Każdy punkt ma jeden typ skrzyń. Sprawdź dalszy odbiór lżejszych po pominięciu cięższej.
