# S103 · Fala 108 · Mikrofilmy między archiwami Podlasia

Propozycja kursów z paletami zabezpieczonych zbiorów. Gracz kompletuje przesyłki, planuje postoje i rozlicza zwroty. Modele mogą powstawać równolegle. Integracja z grą wymaga osobnego zadania.

Czysty C# w Game.Gameplay, pomocnicze typy zagnieżdżone. Jedyna zależność poza biblioteką standardową to game/Assets/_Project/Gameplay/CargoFit.cs. Przed operacją sprawdź CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown lub Incompatible zwróć werdykt bez wyniku operacji. Dane wejściowe są niezależne od pozostałych kart i pozostają niezmienione. Odróżniaj błędne dane od niewykonalności. Sprawdź zakresy, duplikaty definicji, odwołania i przepełnienia. Zachowaj kolejność zdarzeń, remisy rozstrzygaj po ID ordinal. Jednostki to mm, g, grosze i ciągłe minuty symulacji. Okna czasu [od, do), numery klatek z oboma końcami włącznie. Wszystkie reguły umowne i parametry z danych fikcyjnego scenariusza, przykłady WORKING_VALUE.

D102 obowiązuje w całej fali. PLN, stała cena paliwa z danych, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedna firma na profil i raport o północy symulacji. Bez zapisu gry, UI, AI, świata, KTL, kierownic i migracji. D107 wymaga testów offline i przygotowania NUnit EditMode do zbiorczego odbioru.

## B-8401 · Wybór rolek do przewozu · MicrofilmReelPick

Dla żądanych klatek jednego zbioru i spójnych zakresów kopii [a,b] dobierz najmniej rolek. Od najniższego niepokrytego numeru wybieraj rolkę sięgającą najdalej. Zwróć ID i niepokryte numery.

Próba graniczna. Luka między zakresami bez żądanej klatki nie jest brakiem.

## B-8402 · Dobór puszki · MicrofilmCanister

Sprawdź średnicę i szerokość szpuli z wymaganym luzem po obu stronach każdej osi. Spośród pasujących puszek wybierz najmniejszą średnicę wewnętrzną, potem najmniejszą głębokość.

Próba graniczna. Dokładne dopasowanie z luzem przechodzi, zbyt płytka puszka odpada.

## B-8403 · Rozdzielenie kopii · MicrofilmSeparation

Porównaj manifesty dwóch kursów. Według ID zbioru wskaż oryginał i kopię zapasową jadące razem oraz brakujące egzemplarze z par katalogowych.

Próba graniczna. Identyczne numery rolek różnych zbiorów nie tworzą pary.

## B-8404 · Załadunek kaset · MicrofilmTrayLoad

W podanej kolejności wkładaj kasety do pierwszej tacy z wolnym gniazdem i wystarczającym zapasem masy. Zwróć układ, masy z tarą i pominięte ID.

Próba graniczna. Ciężka kaseta bez miejsca nie blokuje kolejnej lekkiej.

## B-8405 · Dostęp do przesyłki na postoju · MicrofilmStackAccess

Dla stosów tac od góry wypisz minimalny zestaw tac obcych do chwilowego zdjęcia, aby wydać wszystkie tace danego oddziału. Podaj szczyt zajętości bufora przy obsłudze stosów pojedynczo i odkładaniu po każdym.

Próba graniczna. Jedną przeszkodę nad dwiema tacami licz raz.

## B-8406 · Okno przekazania archiwum · MicrofilmDeskSlot

Znajdź najwcześniejszy wspólny termin kierowcy i archiwisty po przyjeździe. Scal stykające się okna każdej strony. Czas obsługi to baza plus czas na puszkę.

Próba graniczna. Koniec dokładnie przy zamknięciu jest dopuszczalny.

## B-8407 · Kontrola plomb po drodze · MicrofilmSealTrail

Od początkowej plomby skrzyni śledź kontrole i autoryzowane wymiany wymagające zgodnej starej i nieużytej nowej plomby. Zwróć pierwszą niezgodność i ostatnią pewną plombę.

Próba graniczna. Ponowne użycie pierwszej plomby po wymianie zostaje wykryte.

## B-8408 · Ciągłość rejestracji przewozu · MicrofilmSensorGap

Między wyjazdem i odbiorem znajdź odstępy dłuższe od umownego limitu między odczytami, uwzględniając oba krańce jako punkty kontrolne. Podaj przedziały i sumę przekroczeń.

Próba graniczna. Brak odczytów daje jeden odstęp, równość limitowi nie jest przekroczeniem.

## B-8409 · Postój przed otwarciem skrzyni · MicrofilmDryWait

Z tabeli rosnących progów bezwzględnej różnicy temperatur w dziesiątych częściach stopnia wybierz pierwszy próg obejmujący różnicę. Dodaj przypisany czas do przyjazdu i porównaj z terminem otwarcia.

Próba graniczna. Powyżej ostatniego progu zgłoś brak reguły, bez ekstrapolacji.

## B-8410 · Wybór oddziału zastępczego · MicrofilmReaderRoute

Spośród oddziałów z jednym czytnikiem obsługującym wszystkie wymagane formaty wybierz najkrótszy objazd w metrach pozwalający zakończyć obsługę przed zamknięciem lub na granicy. Czasy dojazdu z danych.

Próba graniczna. Dwa różne czytniki częściowo zgodne nie zastępują jednego.

## B-8411 · Pokwitowanie dostawy · MicrofilmReceipt

Porównaj oczekiwane numery puszek dla oddziału z kolejnymi skanami. Zwróć braki, obce numery przy pierwszym odczycie oraz indeksy powtórzeń.

Próba graniczna. Powtórne zeskanowanie obcej puszki trafia tylko do powtórzeń.

## B-8412 · Odbiór do ponownego skanowania · MicrofilmRescan

Przetnij zgłoszone wadliwe zakresy klatek z zakresami poszczególnych rolek jednego zbioru. Zwróć ID do odbioru i liczbę różnych wadliwych klatek na rolkę bez rozwijania zakresów.

Próba graniczna. Nakładające się zgłoszenia liczą wspólny koniec raz.

## B-8413 · Zwrot pustych stojaków · MicrofilmReturnRack

Z liczby pustych stojaków każdego typu, wysokości pierwszego i przyrostu po zagnieżdżeniu oblicz minimum miejsc paletowych przy limicie wysokości. Typów nie mieszaj.

Próba graniczna. Pierwszy mieści się dokładnie, drugi wymaga osobnego miejsca.

## B-8414 · Rozliczenie kaucji za kasety · MicrofilmDeposit

Dla wydanych kaset z kwotami kaucji uznaj tylko pierwszy zwrot każdej w stanie przyjętym bez zastrzeżeń. Zwróć kwotę do wypłaty i saldo według oddziału wydania.

Próba graniczna. Zwrot po odrzuconej próbie jest ważny, drugi poprawny nie podwaja wypłaty.

## B-8415 · Raport nocnego kursu · MicrofilmNightLedger

Dla wskazanego dnia symulacji zsumuj opłacone przekazania według chwili płatności i opłaty postojowe według minut przecięcia postoju z dniem. Zwróć przychód, koszt i wynik w groszach.

Próba graniczna. Płatność o północy należy do nowego dnia, postój przez północ rozdziel bez podwójnego naliczenia.
