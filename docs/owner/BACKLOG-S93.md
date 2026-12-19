# S93 · Fala 98 · Paletowy przewóz zbiorów między bibliotekami Podlasia

Propozycja dla lidera. Każda karta dostaje własne dane kursu i działa osobno. MODEL zastępuje się nazwą z nagłówka. Integracja z grą pozostaje osobnym zadaniem.

Model Game.Gameplay.MODEL ma być czystym C# z typami zagnieżdżonymi. Kurs paletowy wymaga CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown lub Incompatible zwróć werdykt bez wyniku operacji. Poza CargoFit używaj tylko biblioteki standardowej. Dane wejściowe przekazuje wywołujący. Bez zależności od innych kart i modyfikacji wejść. Odróżnij błędne dane od niewykonalności. Kontroluj ID, powielone definicje, zakresy i przepełnienia. Zachowaj kolejność zdarzeń. Pozostałe remisy rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i ciągłe minuty symulacji. Okna [od, do) pozwalają zakończyć obsługę na granicy. Parametry z danych, przykłady WORKING_VALUE.

D102 obowiązuje w całej fali. PLN, stała cena paliwa z danych, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedna firma na profil i raport o północy symulacji. Bez zapisu gry, UI, AI, świata, KTL, kierownic i migracji. D107 wymaga testów offline i przygotowania NUnit EditMode do zbiorczego odbioru.

## B-7401 · Pakowanie księgozbioru · BookRelayCartons

Dla każdej filii sumuj grubości tomów w kolejności katalogowej. Po przekroczeniu długości rzędu otwórz nowy karton bez cofania. Sprawdź dokładne wypełnienie i za duży tom.

## B-7402 · Kompletność roczników · BookRelaySerials

Porównaj oczekiwane zakresy numerów czasopism z listą skanów dla każdego tytułu. Wypisz luki jako przedziały i duplikaty osobno. Sprawdź brak pierwszego i ostatniego numeru.

## B-7403 · Podział egzemplarzy · BookRelayLoanSplit

Przydziel dostępne egzemplarze tytułu filiom po jednym w rundzie według ID aż do pokrycia zamówień lub wyczerpania. Zwróć braki. Sprawdź ostatnią sztukę i zerowy zapas.

## B-7404 · Obciążenie regałów transportowych · BookRelayShelfLoad

Zsumuj masy skrzyń według półki i całego regału z tarą. Zwróć oba rodzaje przeciążeń. Sprawdź limit łączny przy poprawnych półkach i gram nad limitem półki.

## B-7405 · Plomby zbiorów specjalnych · BookRelaySealTrail

Odtwórz dla każdej skrzyni kolejne zmiany plomb wymagające zgodności starego numeru i globalnie nowego numeru. Wskaż pierwszą niezgodność. Sprawdź powrót do pierwszej plomby.

## B-7406 · Kursy windy archiwum · BookRelayLiftTrips

Dziel kolejkę wózków na kolejne maksymalne grupy według udźwigu i liczby miejsc z uwzględnieniem masy operatora. Zwróć grupy lub niewykonalny wózek. Sprawdź oba limity niezależnie.

## B-7407 · Przerwy na czas spotkań · BookRelayReadingRoom

Znajdź najwcześniejszy ciągły rozładunek od przyjazdu w godzinach otwarcia poza sumą spotkań autorskich. Sprawdź nakładanie spotkań i koniec dokładnie przy zamknięciu.

## B-7408 · Przenoszenie pod zadaszenie · BookRelayDryTransfer

Dla każdego kartonu policz czas poza zadaszeniem podczas opadów jako przecięcie przedziału przenosin z unią opadów. Wskaż przekroczenia limitu. Sprawdź styk i podwójny wpis deszczu.

## B-7409 · Wymiana skrzyń · BookRelayBranchSwap

Na przystankach najpierw wydawaj pełne skrzynie filii, potem przyjmuj zwroty. Zwróć szczyt zajętości i pierwsze przekroczenie miejsc. Sprawdź wymianę przy pełnym aucie i ponowne wydanie.

## B-7410 · Błędne sortowanie · BookRelayScanRoute

Porównaj docelową filię kodu skrzyni z faktycznym skanem odbioru. Rozdziel błędny adres, nieznane kody i braki. Sprawdź wzajemną zamianę dwóch filii i podwójny skan.

## B-7411 · Pilny zwrot tytułu · BookRelayRecall

Z indeksu tomów w zaplombowanych skrzyniach wskaż skrzynie do zatrzymania dla listy wycofanych tytułów oraz liczbę pozostałych tomów w nich. Sprawdź dwa trafienia w jednej skrzyni i brak trafień.

## B-7412 · Powrót do magazynu · BookRelayReturnLoop

Z wariantów powrotu przez punkt zwrotu wybierz najkrótszy dystans pozwalający oddać zbiory przed terminem z uwzględnieniem oczekiwania i obsługi. Sprawdź remis i spóźnienie o minutę.

## B-7413 · Saldo skrzyń obiegowych · BookRelayCrateDebt

Rozlicz wydania i zwroty według filii z saldem otwarcia. Odrzuć pierwszy zwrot ponad saldo nawet gdy późniejsze wydanie wyrówna sumę. Sprawdź zwrot do innej filii i wyzerowanie.

## B-7414 · Rozliczenie przewozu zbiorów · BookRelayFreightBill

Policz należność z podstawy za kurs i stawki za odebraną skrzynię do limitu umowy. Odmowy pomiń. Sprawdź przekroczenie limitu i brak odbiorów przy należnej podstawie.

## B-7415 · Zbiory w drodze · BookRelayMidnight

Na północ symulacji wypisz według filii skrzynie nadane przed granicą bez odbioru przed nią. Sprawdź odbiór i nadanie dokładnie o północy oraz brak odbioru.

