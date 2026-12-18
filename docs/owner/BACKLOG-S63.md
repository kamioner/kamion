# S63 · Fala 68 · Płytki ceramiczne z hurtowni na Podlasiu

Propozycja zlecenia paletowego od doboru partii po zwrot nadwyżek. B-4401–4405 dotyczą kompletacji, B-4406–4410 dostawy, B-4411–4415 reklamacji i zwrotów. Każdy etap przyjmuje dane bezpośrednio. Wspólna zależność to istniejący CargoFit.Check z wymaganiem Pallets. Parametry i przykłady to WORKING_VALUE. D102–107 bez zmian. Testy offline, Unity zbiorczo.

## B-4401 · Ile kartonów zamówić (CeramicCartons)

Do powierzchni posadzki dodaj zapas w promilach. Podziel przez krycie kartonu i zaokrąglij w górę tylko raz. Zwróć kartony i nadwyżkę ponad zapotrzebowanie z zapasem. Sprawdź dokładną wielokrotność i jeden mm² ponad nią.

## B-4402 · Jeden odcień na pomieszczenie (CeramicShade)

Zsumuj wolne kartony produktu według pary odcień i kaliber. Wybierz najmniejszy wystarczający zapas jednej pary, remis według odcienia i kalibru. Pokaż brak względem najlepszej pary, gdy wystarczyłaby tylko mieszanka.

## B-4403 · Podział partii między pokoje (CeramicRooms)

Przypisz każdemu pokojowi jedną partię tego produktu, dzieląc zapas między pokoje bez przekroczeń. Zwróć pierwszy pełny przydział w kolejności ID pokoi i partii albo brak. Sprawdź pułapkę zachłanną dla zapasów 6 i 4 oraz potrzeb 4 i 6. Ustal jawny limit rozmiaru próby i zgłoś przekroczenie osobno.

## B-4404 · Rezerwa na wymianę (CeramicReserve)

Dla każdej partii oddziel wymaganą rezerwę serwisową od wolnych kartonów po wcześniejszych blokadach. Oblicz ile można teraz wydać i ile brakuje do zamówienia. Sprawdź niedobór samej rezerwy i blokadę większą od stanu.

## B-4405 · Warstwy na palecie (CeramicLayers)

Wyznacz pojemność jednorodnej palety z kartonów na warstwę, wysokości warstwy, masy kartonu, tary i wysokości podstawy oraz limitów brutto i wysokości. Dopuść niepełny wierzch. Podaj liczbę palet i układ ostatniej. Sprawdź limit masy wewnątrz warstwy i brak miejsca na warstwę.

## B-4406 · Wózek w punkcie dostawy (CeramicForks)

Dla palety wybierz udźwig z tabeli progów maksymalnej odległości środka ładunku od czoła wideł. Weź pierwszy próg obejmujący odległość, bez ekstrapolacji. Porównaj z brutto. Sprawdź równość, przejście do niższego udźwigu i brak wpisu. To reguła gry.

## B-4407 · Dostęp do palet przy rozładunku (CeramicAisle)

Dla pasów od drzwi w głąb i kolejności odbiorców policz obce palety wymagające czasowego wyjęcia przed ostatnią paletą danego odbiorcy w każdym pasie. Po postoju przywróć ich kolejność. Sprawdź wspólną przeszkodę dla dwóch palet i ponowne przestawienie na następnym postoju.

## B-4408 · Wolny termin rozładunku (CeramicRamp)

Scal zajęte przedziały rampy i znajdź pierwszą ciągłą lukę na przygotowanie oraz rozładunek od przyjazdu w granicach otwarcia. Zwróć początek i czas czekania. Sprawdź nakładanie rezerwacji i koniec dokładnie przy następnej rezerwacji.

## B-4409 · Pomyłka przy wydaniu (CeramicScan)

Porównaj manifest kartonów z uporządkowanymi skanami bieżącego punktu. Rozdziel wydane poprawnie, obce z innego punktu, nieznane, brakujące i powtórne skany. Sprawdź powtórkę obcego kodu bez podwójnego wydania.

## B-4410 · Uszkodzenia w kartonie (CeramicChips)

Zgłoszenia odprysków podają karton i pozycje sztuk. Policz unikalne uszkodzone sztuki oraz nienaruszone pełne kartony według manifestu. Sprawdź dwa zgłoszenia tej samej sztuki i pozycję poza kartonem.

## B-4411 · Czy wystarczy na dokończenie podłogi (CeramicCoverage)

Policz powierzchnię dostępną z dobrych sztuk zgodnych z produktem, odcieniem i kalibrem wzorca. Zwróć brak powierzchni i minimalną liczbę dodatkowych pełnych kartonów wzorca. Sprawdź zapas obcego odcienia oraz brak jednej sztuki.

## B-4412 · Skąd dowieźć brakujące kartony (CeramicResupply)

Z magazynów mających cały brak w wymaganej partii wybierz najwcześniejszą dostawę do terminu. Uwzględnij dojazd do magazynu, gotowość, obsługę i dalszy przejazd. Przy remisie wybierz krótszą trasę. Sprawdź bliższy magazyn oczekujący na towar i spóźnienie wszystkich.

## B-4413 · Zwrot nadwyżek po remoncie (CeramicReturns)

Z listy zwrotów przyjmij raz tylko zamknięte kartony z potwierdzonego wydania, jeszcze niezwrócone i w terminie liczonym od wydania. Podaj powód odrzucenia według kolejności kontroli opisanej w teście. Sprawdź ostatnią minutę terminu i ponowną próbę.

## B-4414 · Wycena uznanych zwrotów (CeramicCredit)

Rozdziel rabat pozycji w groszach równo na kartony z faktury, resztę po groszu według ID. Zsumuj ceny po rabacie tylko dla wskazanych uznanych zwrotów. Sprawdź niezależność od kolejności oraz zgodność pełnego zwrotu z fakturą. Nie księguj.

## B-4415 · Rozliczenie stojaków transportowych (CeramicRacks)

Odtwórz stan stojaków z uporządkowanych wydań i odbiorów według ID stojaka i klienta. Pokaż otwarte wydania z wiekiem na koniec kursu oraz błędne zdarzenia bez zmiany stanu. Sprawdź zwrot przez obcego klienta i ponowne wydanie po zwrocie.
