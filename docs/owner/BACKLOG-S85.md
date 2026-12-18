# S85 · Fala 90 · Mobilne planetarium na trasie między szkołami Podlasia

Propozycja scenariusza transportu paletowego. Szkoły zamawiają pokazy, kierowca dowozi zestawy i odbiera sprzęt. Każdy model przyjmuje własne dane kursu. Integracja osobno.

Model Game.Gameplay.MODEL ma być czystym C# z typami zagnieżdżonymi. Kurs paletowy wymaga CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown lub Incompatible zwróć werdykt bez wyniku operacji. Poza CargoFit używaj tylko biblioteki standardowej. Dane wejściowe przekazuje wywołujący. Bez zależności od innych kart i modyfikacji wejść. Odróżnij błędne dane od niewykonalności. Kontroluj ID, powielone definicje, zakresy i przepełnienia. Zachowaj kolejność zdarzeń. Pozostałe remisy rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i ciągłe minuty symulacji. Okna [od, do) pozwalają zakończyć obsługę na granicy. Parametry z danych, przykłady WORKING_VALUE.

D102 obowiązuje w całej fali. PLN, stała cena paliwa z danych, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedna firma na profil i raport o północy symulacji. Bez zapisu gry, UI, AI, świata, KTL, kierownic i migracji. D107 wymaga testów offline i przygotowania NUnit EditMode do zbiorczego odbioru.

## B-6601 · Ile seansów zamówić (DomeSeats)

Podziel uczniów szkoły na minimalną liczbę seansów z limitem miejsc pomniejszonym o stałą obsadę na każdym pokazie. Zwróć liczebności kolejnych grup, zapełniając wcześniejsze. Sprawdź pustą szkołę, pełny ostatni pokaz i brak miejsc dla uczniów.

## B-6602 · W której sali rozstawić kopułę (DomeHall)

Wybierz najmniejszą powierzchniowo wolną salę mieszczącą średnicę kopuły z marginesem po obu stronach obu osi i wymaganą wysokością. Podaj powody odrzucenia pozostałych niedopasowanych sal. Sprawdź styk, niski sufit i remis.

## B-6603 · Komplet sprzętu na wyjazd (DomeKit)

Zsumuj wymagania równoczesnych stanowisk według typu modułu i odejmij sprawne egzemplarze z magazynu. Zwróć deficyty i rezerwę. Sprawdź wspólny typ, uszkodzony projektor i nadmiar innego typu.

## B-6604 · Przejazd skrzyń przez wejście (DomeRamp)

Dla każdej sztywnej skrzyni na palecie sprawdź wszystkie bramy w jednej orientacji poziomej na cały korytarz. Zwróć dopuszczalne orientacje i pierwszą przeszkodę dla każdej odrzuconej. Sprawdź bramy wymagające przeciwnych orientacji przy podanych limitach długości, szerokości i wysokości.

## B-6605 · Ochrona optyki w stosie (DomeStack)

Dla stosu od dołu do góry policz masę nad każdą skrzynią i przekroczenia jej nośności. Podaj ID przeciążonych skrzyń. Sprawdź zerowy limit optyki na szczycie, równość i przeciążenie sumą kilku warstw.

## B-6606 · Kolejność wydań z naczepy (DomeStops)

Dla szeregu palet od drzwi i kolejności szkół wykryj pierwszą szkołę wymagającą przestawienia cudzej palety. Podaj unikalne blokujące ID przed ostatnią jej paletą po usunięciu wcześniejszych dostaw. Sprawdź przeplot, pustą dostawę i nieznaną szkołę.

## B-6607 · Rozładunek między dzwonkami (DomeBell)

Odejmij zakazy wjazdu podczas przerw od okna dostępu do dziedzińca. Znajdź najwcześniejszy ciągły rozładunek od przyjazdu. Zwróć początek i czas oczekiwania. Sprawdź nakładające się zakazy, styk i za krótkie luki.

## B-6608 · Gotowość przed pierwszym seansem (DomeSetup)

Po rozładunku równolegle rozpocznij montaż kopuły i stabilizację optyki. Kalibracja czeka na oba etapy i dostęp do zasilania. Zwróć czas gotowości, wszystkie ograniczające etapy i zapas do pokazu. Sprawdź remis, późny prąd i spóźnienie.

## B-6609 · Czy wystarczy przyłącze (DomePower)

Z przedziałów pracy urządzeń i poborów w W wyznacz szczyt sumy oraz pierwszy ciągły okres przekroczenia limitu szkoły. Sprawdź jednoczesne wyłączenie i start, zmianę obciążenia w trakcie przeciążenia i dokładny limit.

## B-6610 · Które pokazy zmieszczą się przed odjazdem (DomeShows)

Z wybieralnych ustalonych przedziałów seansów wybierz maksimum liczby niekolidujących pokazów od gotowości do demontażu. Po każdym wymagaj przerwy także przed demontażem. Wybieraj najwcześniejszy koniec. Sprawdź długi pokaz zamiast dwóch krótkich, remis i granicę przerwy.

## B-6611 · Skutki opóźnienia dla szkół (DomeDelay)

Propaguj opóźniony wyjazd po ustalonej trasie z czasami jazdy, najwcześniejszymi wejściami i czasami obsługi. Porównaj z przebiegiem bez opóźnienia. Zwróć przesunięcia rozpoczęć i pierwszą szkołę bez przesunięcia. Sprawdź częściowe i pełne pochłonięcie zwłoki.

## B-6612 · Odbiór po ostatniej grupie (DomePickup)

Dla każdego modułu znajdź koniec ostatniego użycia i dodaj wymagane studzenie oraz pakowanie. Moduły obsługiwane niezależnie. Podaj najwcześniejszy wspólny odbiór i krytyczne ID. Sprawdź wielokrotne użycie, remis i moduł już spakowany.

## B-6613 · Gdzie został projektor (DomeCustody)

Odtwórz przekazania skrzyń między autem a szkołami od stanu początkowego. Przy pierwszym błędnym nadawcy zwróć indeks i oczekiwanego posiadacza bez zastosowania zdarzenia. Na końcu poprawnej serii wypisz skrzynie poza autem. Sprawdź powtórne wydanie i pełny zwrot.

## B-6614 · Powrót po zapomniany moduł (DomeDetour)

Porównaj podane warianty powrotu do szkoły po sprzęt. Odrzuć te poza godzinami odbioru lub z powrotem do bazy po terminie. Wybierz najmniej dodatkowych metrów, potem najwcześniejszy powrót. Sprawdź krótszy niewykonalny wariant, czekanie i brak rozwiązania.

## B-6615 · Rozliczenie trasy pokazowej (DomeLedger)

Według czasu zapłaty przypisz opłacone kursy jednej firmy do dni symulacji. Dla każdego dnia zwróć przychód, koszt paliwa i saldo w groszach. Koszt licz na kurs z ml i stałej ceny groszy za litr z danych, zaokrąglaj połówki w górę. Sprawdź północ, niezapłacony kurs, powtórzone ID i stratę.
