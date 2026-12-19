# S89 · Fala 94 · Dostawa i odbiór zapór na podlaskich odcinkach robót

Propozycja dla lidera. Każda karta dostaje własne dane kursu i działa osobno. MODEL zastępuje się nazwą z nagłówka. Integracja z grą pozostaje osobnym zadaniem.

Model Game.Gameplay.MODEL ma być czystym C# z typami zagnieżdżonymi. Kurs paletowy wymaga CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown lub Incompatible zwróć werdykt bez wyniku operacji. Poza CargoFit używaj tylko biblioteki standardowej. Dane wejściowe przekazuje wywołujący. Bez zależności od innych kart i modyfikacji wejść. Odróżnij błędne dane od niewykonalności. Kontroluj ID, powielone definicje, zakresy i przepełnienia. Zachowaj kolejność zdarzeń. Pozostałe remisy rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i ciągłe minuty symulacji. Okna [od, do) pozwalają zakończyć obsługę na granicy. Parametry z danych, przykłady WORKING_VALUE.

D102 obowiązuje w całej fali. PLN, stała cena paliwa z danych, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedna firma na profil i raport o północy symulacji. Bez zapisu gry, UI, AI, świata, KTL, kierownic i migracji. D107 wymaga testów offline i przygotowania NUnit EditMode do zbiorczego odbioru.

## B-7001 · Zapory na odcinkach robót · DetourPanels

Dla rozłącznych odcinków podaj liczbę paneli stałej długości z zakładką między sąsiadami. Końcówki nie przechodzą na następny odcinek. Sprawdź dokładne pokrycie, dodatkowy mm i zakładkę równą długości.

## B-7002 · Podstawy pod zapory · DetourFeet

Policz podstawy według unikalnych ID końców paneli. Dwa sąsiednie panele mogą dzielić podporę, trzeci wymaga zgłoszenia konfliktu. Sprawdź zamknięty obwód, pętlę własną i osobny panel.

## B-7003 · Lampy dla brygad · DetourLamps

Zapotrzebowanie brygad według typu lampy pomniejsz o sprawne sztuki na miejscu. Rozdziel zapas bazy według kolejności zgłoszeń. Zwróć braki i resztę. Sprawdź nadwyżkę lokalną, dwa konkurujące zgłoszenia i inny typ.

## B-7004 · Komplety montażowe · DetourKits

Z receptury zestawu i zapasu części wyznacz maksymalną liczbę pełnych kompletów do limitu zamówienia, reszty i części brakujące do całego zamówienia. Sprawdź brak pozycji, pustą recepturę i dwa równoczesne ograniczenia.

## B-7005 · Stojaki transportowe · DetourRacks

Podziel jednakowe panele na stojaki według liczby gniazd i dopuszczalnej masy brutto z tarą. Zwróć obsadę i masy przy zapełnianiu kolejno. Sprawdź limit masy dokładnie, ostatni niepełny stojak i za ciężki panel.

## B-7006 · Kolejność załadunku · DetourDeck

Dla pojedynczego rzędu stojaków ładowanego od tyłu ustal kolejność wkładania od ostatniego przystanku do pierwszego. Zachowaj kolejność wejścia w grupie. Sprawdź sumę długości z odstępem tylko między stojakami, przekroczenie o mm i nieznany przystanek.

## B-7007 · Wydanie z bazy · DetourPickup

Znajdź najwcześniejszy ciągły termin załadunku po przyjeździe kierowcy w oknie magazynu poza zajętością wózka. Zwróć czas oczekiwania. Sprawdź nachodzące blokady, styk okien i brak miejsca.

## B-7008 · Spotkanie z pilotem · DetourConvoy

Wyznacz pierwszy wspólny wyjazd ciężarówki i pilota po ich przyjazdach w jednym z okien przejazdu. Cały przejazd musi się zmieścić. Podaj oczekiwanie obu stron. Sprawdź nieposortowane okna, koniec na granicy i spóźnienie pilota.

## B-7009 · Wjazd do strefy rozładunku · DetourAccess

Spośród wjazdów mieszczących zestaw z podanymi zapasami szerokości łącznej i wysokości wybierz najkrótszy dojazd. Dla odrzuconych wypisz oba niedobory w mm. Sprawdź równość wymiarów, remis i brak przejazdu.

## B-7010 · Dostęp do stojaków · DetourDrop

Dla stosu od drzwi i zbioru stojaków zamówionych na przystanku ustal dostępny prefiks, pierwszy blokujący stojak i pozostałe zamówione ID. Sprawdź pełny dostęp, blokadę na początku i ID spoza auta.

## B-7011 · Protokół przekazania · DetourReceipt

Porównaj manifest sztuk z podpisanymi zdarzeniami przyjęcia lub odmowy. Rozdziel przyjęte, odmówione, obce i niezgłoszone ID. Powtórzenie identycznego wpisu pomiń, sprzeczność zgłoś. Sprawdź też pusty protokół.

## B-7012 · Doby najmu zapór · DetourRental

Dla każdej wydanej sztuki nalicz rozpoczęte okresy od wydania do zwrotu lub chwili raportu, według długości okresu i stawki z danych. Pokaż oddzielnie należności zamknięte i szacunki otwarte. Sprawdź zerowy czas, pełny okres i minutę ponad.

## B-7013 · Odbiór po zakończeniu robót · DetourCollect

Dobierz całe palety zwrotne w kolejności zgłoszeń do wolnej masy i miejsc. Pomijaj niemieszczące się i próbuj dalej. Podaj przyczynę pozostawienia każdej. Sprawdź lżejszą po ciężkiej, wyczerpanie miejsc i idealne dopasowanie.

## B-7014 · Sortowanie zwróconych paneli · DetourRepair

Podziel panele po kontroli na gotowe, do naprawy i do ponownej kontroli. Każda wykryta wada wymaga naprawy, bez wad wymagaj kompletu obowiązkowych oględzin. Sprawdź wadę przy niepełnej kontroli, brak oględzin i nieznany punkt kontroli.

## B-7015 · Rozliczenie kaucji · DetourDeposit

Dla każdej sztuki z kaucją rozdziel kwotę na zwrot, potrącenie do wysokości kaucji według zatwierdzonej szkody i środki wstrzymane przy braku decyzji. Nadwyżkę szkody pokaż osobno. Sprawdź bilans, decyzję zerową i szkodę ponad kaucję.
