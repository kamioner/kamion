# S58 · Fala 63 · Ziemniaki z podlaskich pól

Propozycja scenariusza od zbioru do zwrotu skrzyniopalet. B-3901–3915 zarezerwowane przez codex-game-triage63-s25. Każda decyzja korzysta z osobnych danych kursu i CargoFit.Check dla Pallets z main a7e8a8be90. Kolejność opisuje rozgrywkę, wszystkie modele można wykonać równolegle. Bez zmian D102–106. Parametry próbne WORKING_VALUE. D107 przewiduje testy offline i zbiorczy odbiór Unity.

## B-3901 · Odbiór z kwater pola (PotatoHarvestPickup)

Z dziennych zbiorów w kg odejmij wcześniejsze odbiory osobno dla każdej kwatery. Wskaż kwatery z co najmniej jedną pełną skrzyniopaletą według pojemności z danych i resztę kg. Nadmierny odbiór zgłoś z ID kwatery.

## B-3902 · Sadzeniaki dla gospodarstwa (PotatoSeedOrder)

Z powierzchni pola w m² i dawki w kg na hektar oblicz wymaganą liczbę całych worków po zaokrągleniu w górę. Sprawdź dostępność worków właściwej odmiany, dokładną wielokrotność i przekroczenie o ułamek kg.

## B-3903 · Kaliber dla sortowni (PotatoSizeBands)

Rozdziel liczności bulw z histogramu średnic w mm do przedziałów [od, do). Zlicz poza klasami, odrzuć nakładanie przedziałów. Sprawdź wspólną granicę i zachowanie sumy.

## B-3904 · Próba jakościowa odbiorcy (PotatoLotSample)

Z liczby zbadanych i uszkodzonych bulw oraz dopuszczalnego udziału w promilach określ przyjęcie partii jadalnej. Porównuj bez zaokrąglania. Równość przechodzi, pusta próba daje brak oceny, licznik ponad próbę to błąd.

## B-3905 · Przekierowanie do krochmalni (PotatoPressDiversion)

Dla odrzuconej partii wybierz otwartą krochmalnię przyjmującą odmianę i cały tonaż w kg. Maksymalizuj przychód po odjęciu podanego kosztu dojazdu. Zwróć brak opłacalnej trasy przy ujemnych wynikach, sprawdź wynik zerowy.

## B-3906 · Tara mieszanych skrzyń (PotatoBinTare)

Od masy brutto ładunku odejmij sumę tar różnych typów skrzyń według liczności. Nieznana tara blokuje wycenę masy netto. Sprawdź puste skrzynie oraz brutto poniżej tary.

## B-3907 · Wymiana skrzyń u rolnika (PotatoBinExchange)

Rozlicz po typie dług przewoźnika w pustych skrzyniach po odbiorze pełnych i wydaniu pustych. Nadwyżkę wydanych pokaż jako kredyt u rolnika. Sprawdź zmianę znaku i brak kompensacji między typami.

## B-3908 · Osuszanie przed załadunkiem (PotatoDryingWindow)

Zsumuj minuty osuszania partii w unii podanych okresów pracy wentylacji od wykopania do przyjazdu. Zwróć brakujący czas do wymogu z danych. Sprawdź nakładanie okresów i przycięcie do obu granic.

## B-3909 · Dwa ważenia na skupie (PotatoWeighTickets)

Połącz ważenia wjazdowe i wyjazdowe według kursu i pojazdu niezależnie od kolejności danych. Wylicz masę wyładunku. Wyróżnij brak pary, podwójny wjazd, wyjazd przed wjazdem i wzrost masy.

## B-3910 · Mycie ziemniaków przed wysyłką (PotatoWashLine)

Wylicz całe partie pojemnika myjni i ostatnią niepełną partię dla zadanej masy. Każdy cykl zużywa stałą ilość wody z danych. Zwróć zapotrzebowanie i masę nieumytą przy ograniczonym zapasie. Sprawdź dokładną wielokrotność i brak wody.

## B-3911 · Rezerwacja komory dla odmiany (PotatoColdStore)

Wybierz pojedynczą komorę pustą lub z tą samą odmianą, minimalizując liczbę wolnych miejsc po odjęciu zajętych, zarezerwowanych i nowej dostawy. Sprawdź pełną rezerwację i brak miejsca mimo wystarczającej sumy w różnych komorach.

## B-3912 · Rozliczenie masy po sortowaniu (PotatoGradeSplit)

Porównaj masę netto partii z sumą mas jadalnych, przemysłowych i odpadu. Zwróć podpisaną różnicę netto minus suma i zgodność w granicach tolerancji w gramach. Sprawdź obie granice oraz nadmiar o gram.

## B-3913 · Podział zapłaty za wspólny kurs (PotatoSupplierShare)

Rozdziel podaną kwotę w groszach proporcjonalnie do przyjętych kg od rolników metodą największych reszt. Sprawdź remis reszt, zerową masę jednego dostawcy, brak podstawy podziału i dokładną sumę groszy.

## B-3914 · Wycofanie partii z dostaw (PotatoRecallTrace)

Z relacji partia–skrzynia oraz skrzynia–odbiorca dla jednego kursu zwróć unikalnych odbiorców wskazanej partii i skrzynie bez potwierdzenia odbioru. Sprawdź powtórzony skan, obcą partię i nieznany numer partii.

## B-3915 · Powrót po puste skrzynie (PotatoReturnSweep)

W kolejności punktów powrotu zabieraj całe puste skrzynie do limitu miejsc i masy. Zwróć odbiór i pozostałość na punkt. Każdy punkt ma jeden typ skrzyń. Sprawdź dalszy odbiór lżejszych po pominięciu cięższej.

