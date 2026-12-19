# S94 · Fala 99 · Transport zegarów wieżowych do renowacji na Podlasiu

Dyspozytor planuje kursy między warsztatem a wieżami. Gracz sprawdza, czy zabrał właściwe części, kiedy może przekazać je ekipie i co warto zabrać w drodze powrotnej. To propozycja modeli dla fikcyjnych zleceń. Podłączenie do gry wymaga osobnego zadania.

Każdy model działa niezależnie w Game.Gameplay. Czysty C#, typy pomocnicze zagnieżdżone. Jedyna zależność poza biblioteką standardową to scalony Gameplay/CargoFit.cs. Zacznij od CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown lub Incompatible zwróć werdykt bez wyniku operacji. Dane wejściowe przekazuje wywołujący. Nie zmieniaj ich. Odróżnij błędne dane od niewykonalności, kontroluj ID, zakresy i przepełnienia. Zachowaj kolejność zdarzeń, remisy według ID ordinal. Jednostki to mm, g, grosze i ciągłe minuty symulacji. Okna [od, do) dopuszczają koniec na granicy. Parametry z danych, przykłady WORKING_VALUE.

D102 obowiązuje w całej fali. PLN, stała cena paliwa z danych, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedna firma na profil i raport o północy symulacji. Bez zapisu gry, UI, AI, świata, KTL, kierownic i migracji. D107 wymaga testów offline i przygotowania NUnit EditMode do zbiorczego odbioru.

## B-7501 · Które tarcze można odebrać · ClockDialSectors

Dla każdej tarczy sprawdź komplet sektorów od 1 do N z tej samej rewizji. Wypisz braki, duble i obce rewizje. Sprawdź sektor zastąpiony starszą wersją i numer poza zakresem.

## B-7502 · Dobór pary wskazówek · ClockDialHands

Dobierz godzinową i minutową o wymaganych mocowaniach i długościach w tolerancji. Minimalizuj sumę odchyleń, potem masę pary. Sprawdź styk tolerancji i brak drugiej roli.

## B-7503 · Stojak do przewozu tarczy · ClockDialCradle

Dla pionowej tarczy sprawdź szerokość i wysokość według średnicy oraz głębokość według grubości. Dodaj luz na każdej ściance. Wybierz najlżejszy pasujący stojak. Sprawdź brak milimetra i dokładne dopasowanie.

## B-7504 · Przekładki między tarczami · ClockDialSlots

Wstawiaj tarcze w zadanej kolejności do jednego stojaka. Odejmij dwie osłony końcowe i przekładkę tylko między sąsiadami. Zwróć najdłuższy mieszczący się prefiks i wolną głębokość. Sprawdź pusty stojak i pierwszą odmowę.

## B-7505 · Komplet odważników napędu · ClockDialWeights

Dla dwóch oznaczonych napędów wybierz po jednym różnym odważniku w zadanych zakresach mas. Minimalizuj łączną masę. Sprawdź sytuację, gdy najlżejszy pasuje do obu, a drugi tylko do pierwszego.

## B-7506 · Skrzynie mechanizmów · ClockDialCases

Rozlicz brutto każdej palety z tary, skrzyń i mechanizmów według przypisań. Zwróć przekroczenia limitu każdej palety i całego kursu w gramach. Sprawdź podwójne przypisanie i przeciążenie wyłącznie zestawu.

## B-7507 · Dojście do okna montażowego · ClockDialAccess

Od okna pracy podnośnika odejmij sumę blokad placu i znajdź najwcześniejszy ciągły czas na rozładunek po przyjeździe. Sprawdź nakładanie blokad i zakończenie dokładnie przed blokadą.

## B-7508 · Przekazanie mechanizmu ekipie · ClockDialCrew

Znajdź najwcześniejszy wspólny przedział dostępności kierowcy, zegarmistrza i gospodarza wystarczający na protokół. Scal stykające się dyżury tej samej osoby. Sprawdź zgodność parami bez wspólnego terminu.

## B-7509 · Kolejność zdejmowania skrzyń · ClockDialOrder

Z relacji „zdejmij przed” wyznacz kolejność rozładunku przy drzwiach, wybierając najmniejsze dostępne ID. Zgłoś cykl bez planu częściowego. Sprawdź rozgałęzienie i nieznaną skrzynię.

## B-7510 · Odbiór pod plombą · ClockDialSeal

Śledź założenie, autoryzowane otwarcie i ponowne zaplombowanie skrzyni. Porównaj ostatnią aktywną plombę ze skanem na miejscu. Wskaż pierwszą niezgodność. Sprawdź starą plombę po wymianie i otwarcie bez zgody.

## B-7511 · Wymiana napędu na wieży · ClockDialSwap

Dla kolejnych postojów najpierw wydaj nowy napęd przypisany do wieży, potem dodaj stary na powrót. Wyznacz szczyt masy z uwzględnieniem startu i pierwszy postój ponad limit. Sprawdź cięższy zwrot i powtórne wydanie.

## B-7512 · Kiedy wrócić po naprawione zegary · ClockDialBench

Przydzielaj mechanizmy według przyjazdu do najwcześniej dostępnego zgodnego stołu warsztatowego. Podaj koniec ostatniej naprawy i zapas do odbioru. Sprawdź zajęty stół, równoczesne przyjazdy i brak zgodnego stanowiska.

## B-7513 · Zwrot wypożyczonych stojaków · ClockDialLoan

Połącz wydania i zwroty po numerze stojaka. Policz opłatę za każdą rozpoczętą dobę symulacji po terminie do zwrotu lub chwili wyceny. Oddziel prognozę od należności. Sprawdź zwrot w terminie, minutę później i ponowne wypożyczenie.

## B-7514 · Czy opłaca się podjąć kurs powrotny · ClockDialQuote

Porównaj powrót pusty z ofertami odbioru starych mechanizmów. Od frachtu odejmij różnicę kosztów paliwa i opłat drogowych względem pustego przejazdu. Koszt paliwa za trasę z ml i groszy za litr zaokrąglaj do grosza, połówki w górę. Wybierz największy dodatni zysk. Sprawdź zero i krótszy objazd względem trasy bazowej.

## B-7515 · Rozliczenie etapów renowacji · ClockDialLedger

Zgrupuj opłacone etapy według doby symulacji i wieży. Dla każdej faktury licz tylko pierwsze potwierdzenie płatności, odrzuć sprzeczne kwoty. Sprawdź ponowienie po północy, płatność dokładnie o północy i etap bez zapłaty.
