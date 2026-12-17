# S43 · Naczepa jedzie koleją bez ciągnika · propozycja fali 48

Gracz zostawia naczepę z paletami w terminalu, może wykorzystać ciągnik do innego kursu i planuje odbiór po wyładunku z wagonu. Poniższe modele sprawdzają decyzje na danych fikcyjnego scenariusza. Nie określają rzeczywistych norm kolejowych.

Każda karta korzysta tylko z istniejącego CargoFit.Check dla Pallets. Zdarzenia innych etapów są wejściami. Kolejność opisuje podróż, wszystkie karty można realizować równolegle. D102–107 bez zmian. Bez podpinania scen, zapisu, skórek i rozliczeń. D107 przewiduje próby .NET na kartach i wspólny odbiór Unity.

| ID | Model | Pytanie gracza | Reguła | Próba graniczna |
|---|---|---|---|---|
| B-2401 | RailPair | Które terminale połączyć? | Wśród bezpośrednich połączeń w zadanym kierunku minimalizuj sumę metrów dowozu i odbioru. | Najkrótszy wariant ma tylko kurs odwrotny. |
| B-2402 | RailPocket | Na którym wagonie zmieści się naczepa? | Dopasuj kod mocowania, długość w mm i masę brutto w kg do wolnej kieszeni o najmniejszym zapasie długości. | Dokładne dopasowanie przechodzi, dodatkowy kilogram wyklucza. |
| B-2403 | RailLift | Czy terminale obsłużą przeładunek? | Znajdź wspólną metodę podnoszenia dla naczepy i obu terminali, według preferencji gracza. | Każdy terminal ma inną z dwóch obsługiwanych metod. |
| B-2404 | RailBooking | Czy rezerwacja nadal trzyma miejsce? | Policz wolne miejsca po aktywnych blokadach i potwierdzeniach według ostatniej wersji każdego ID. | Potwierdzenie zastępuje blokadę, inna wygasa dokładnie teraz. |
| B-2405 | RailGate | Kiedy najpóźniej wyjechać do terminala? | Od końca przyjęć odejmij dojazd, kolejkę i kontrolę. Podaj margines względem teraz. | Wyjazd poprzedniej doby i minuta spóźnienia. |
| B-2406 | RailDrop | Kiedy ciągnik może odjechać sam? | Wymagaj przyjęcia właściwej naczepy i późniejszego potwierdzenia odpięcia na tym samym stanowisku. | Odpięcie sprzed przyjęcia lub na sąsiednim stanowisku nie wystarcza. |
| B-2407 | RailShunt | Czy naczepa zdąży na skład? | Znajdź pierwszą wolną lukę pracy ciągnika placowego między odpięciem a zamknięciem składu. | Nachodzące rezerwacje i luka dokładnie na czas manewru. |
| B-2408 | RailTrace | Gdzie została moja naczepa? | Odtwórz ostatni potwierdzony etap z uporządkowanych numerami zdarzeń przyjęcia, załadunku, wyjazdu, przyjazdu i zdjęcia z wagonu. | Powtórka jest neutralna, luka zatrzymuje odtwarzanie przed brakującym etapem. |
| B-2409 | RailDiversion | Gdzie odebrać po zmianie terminala? | Zastosuj ostatnią potwierdzoną zmianę celu dla danego składu i przelicz różnicę metrów odbioru. | Nowsza propozycja bez potwierdzenia nie zmienia celu. |
| B-2410 | RailUnload | Kiedy naczepa będzie na placu? | Od przyjazdu dodaj przygotowanie i czasy zdejmowania naczep do wskazanego ID w kolejności operatora. | Pierwsza i ostatnia naczepa, brak ID w składzie. |
| B-2411 | RailSideJob | Czy zdążę na dodatkowy kurs ciągnikiem? | Między zwolnieniem ciągnika a umówionym odbiorem zmieść dojazd, kurs i powrót. Wybierz największy zapas minut. | Krótszy kurs przegrywa przez odległy powrót. |
| B-2412 | RailRelay | Który ciągnik wysłać po odbiór? | Spośród ciągników firmy ze zgodnym sprzęgiem wybierz najwcześniejszy przyjazd po uwzględnieniu dostępności i dojazdu. | Najbliższy jest zajęty, wolny należy do innej firmy. |
| B-2413 | RailRelease | Czy mogę odebrać tę naczepę? | Sprawdź zgodność upoważnienia z firmą, naczepą i terminalem oraz czas ważności i jednorazowe wykorzystanie. | Użyte upoważnienie i chwila wygaśnięcia blokują wydanie. |
| B-2414 | RailStorage | Ile zapłacę za postój po zdjęciu z wagonu? | Od gotowości do odbioru odlicz darmowe minuty, następnie nalicz każdą rozpoczętą jednostkę według taryfy w groszach. | Koniec darmowego okresu, minuta później i dokładnie pełna jednostka. |
| B-2415 | RailRoadDelta | Ile jazdy oszczędziłem dzięki kolei? | Od metrów wariantu drogowego odejmij dowóz, wszystkie puste przejazdy związane z przewozem i końcową dostawę. | Ujemna oszczędność pozostaje widoczna, odcinek koleją nie zwiększa przebiegu ciągnika. |
