# S62 · Fala 67 · Obsługa podlaskich imprez plenerowych

Propozycja przewozu paletowego od kompletacji sprzętu do zwrotu i wyboru kolejnej trasy. Rezerwacja codex-game-triage67-s25. Każdy model działa osobno na przekazanych danych, po pozytywnej kontroli CargoFit.Feature.Pallets. Bez integracji z UI i zapisem. D102–D106 bez zmian. D107 przewiduje testy offline i zbiorczy odbiór Unity. Przykładowe parametry WORKING_VALUE.

## B-4301 · Kompletność zestawu scenicznego (StageFreightKit)

Pomnóż skład zestawu przez liczbę scen, zsumuj wspólne pozycje i odejmij dostępne skrzynie według SKU. Zwróć braki i nadwyżki osobno. Sprawdź wspólny SKU i brak stanu.

## B-4302 · Palety ze skrzyniami (StageFreightStack)

Podziel skrzynie w zadanej kolejności na kolejne palety, domykając paletę przed przekroczeniem limitu masy lub wysokości. Uwzględnij tarę i wysokość podstawy. Sprawdź dokładny limit i pojedynczą za dużą skrzynię.

## B-4303 · Przejście przez drzwi (StageFreightDoors)

Porównaj szerokość i wysokość każdej palety z otworem po odjęciu luzu z obu stron każdej osi. Obrót w poziomie wymienia głębokość z szerokością tylko za zgodą. Zwróć orientację lub brak miejsca. Sprawdź obrót zabroniony i styk.

## B-4304 · Pierwszy kurs na montaż (StageFreightPriority)

Wybierz niepodzielne palety o największej sumie punktów pilności przy limicie miejsc, każda zajmuje dodatnią liczbę miejsc. Przy remisie preferuj mniej miejsc, potem leksykograficznie najmniejszą listę ID. Sprawdź przypadek porażki wyboru zachłannego i pusty kurs.

## B-4305 · Kolejność rozładunku (StageFreightLane)

Dla niezależnych rzędów od drzwi w głąb znajdź pierwszą paletę zasłaniającą dostawę do wcześniejszego przystanku. Zwróć oba ID i rząd. Sprawdź ten sam przystanek oraz brak konfliktu między rzędami.

## B-4306 · Rezerwacja rampy technicznej (StageFreightBay)

W oknie dostępu znajdź najwcześniejszą ciągłą lukę na obsługę po przyjeździe. Scal zachodzące rezerwacje i przytnij do okna. Sprawdź nieposortowane dane, lukę równą czasowi obsługi i brak terminu.

## B-4307 · Wjazd za kulisy (StageFreightPass)

Dla pojazdu i strefy sprawdź aktywność przepustki w chwili wjazdu z uwzględnieniem chwili cofnięcia. Rozróżnij brak przypisania, wygaśnięcie, cofnięcie i zbyt wczesny przyjazd. Jedna przepustka na parę. Sprawdź cofnięcie dokładnie przy wjeździe.

## B-4308 · Termin dostawy przed próbą (StageFreightSetup)

Dla zadań montażu z czasami i poprzednikami wyznacz najpóźniejszy start rozładunku przed próbą. Po rozładunku niezależne prace biegną równolegle. Zwróć zapas względem ETA. Sprawdź rozwidlenie ze wspólnym końcem, cykl i nieznanego poprzednika.

## B-4309 · Przekazanie skrzyń ekipom (StageFreightScan)

Porównaj manifest ID skrzyni i ekipy z uporządkowanymi skanami. Pierwszy poprawny skan zamyka pozycję. Raportuj obce skrzynie, złą ekipę, duplikaty po zamknięciu i braki. Sprawdź korektę po błędzie.

## B-4310 · Przerwy w pracy rampy (StageFreightPause)

Oblicz koniec rozładunku z przerwami narzuconymi przez organizatora. Praca wznawia się z zachowanym postępem. Zwróć minuty postoju. Sprawdź start w przerwie, nakładanie przerw i zakończenie dokładnie na początku przerwy.

## B-4311 · Odbiór po koncercie (StageFreightStrike)

Dla ekip podaj najwcześniejszy wspólny odbiór po zakończeniu koncertu i indywidualnych czasach pakowania. Uwzględnij przyjazd, czas załadunku i godzinę zamknięcia bramy. Zwróć ekipę kończącą ostatnią i spóźnienie. Sprawdź noc i remis.

## B-4312 · Zwroty do wypożyczalni (StageFreightReturns)

Przypisz zwrócone skrzynie do właścicieli z manifestu, oddziel uszkodzone od sprawnych, wykaż niezwrócone i nieznane ID. Odrzuć sprzeczne stany jednej skrzyni. Sprawdź identyczny ponowny odczyt i dwóch właścicieli tego samego modelu.

## B-4313 · Rozliczenie postoju (StageFreightWaitFee)

Zsumuj długość unii zatwierdzonych okresów czekania w obrębie jednej wizyty. Odejmij darmowe minuty raz i nalicz opłatę za rozpoczęte bloki według danych. Sprawdź nakładanie, próg i minutę ponad blok.

## B-4314 · Zwrot kaucji za wyposażenie (StageFreightDeposit)

Dla każdej pozycji oblicz potrącenie za brak do wysokości jej kaucji, za uszkodzenie mniejszą z wyceny i kaucji, za sprawny zwrot zero. Zwróć sumy zwrotu i potrąceń. Sprawdź zachowanie sumy oraz brak wymaganej wyceny.

## B-4315 · Wybór kolejnego pleneru (StageFreightCircuit)

Odfiltruj oferty nieosiągalne przed końcem okna po przejeździe i obsłudze. Porównaj przychód po koszcie pustego dojazdu z danych, preferuj większy wynik, potem krótszy dojazd. Zwróć brak rekomendacji przy samych stratach. Sprawdź czekanie na otwarcie i wynik zerowy.
