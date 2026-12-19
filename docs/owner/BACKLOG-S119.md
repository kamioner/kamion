# S119 · Fala 124 · Turniej curlingowy na Podlasiu

Gracz kompletuje palety z kamieniami i osprzętem dla hal lodowych, przerzuca sprzęt między sesjami i rozlicza kursy na przełomie doby. Propozycja obejmuje niezależne modele dla dyspozytora. Wszystkie korzystają wyłącznie z biblioteki standardowej i istniejącego `game/Assets/_Project/Gameplay/CargoFit.cs`. Integracja z grą osobno.

Czysty C# w `Game.Gameplay`, typy pomocnicze zagnieżdżone. Przed operacją dla sprzętu na paletach wywołaj `CargoFit.Check(CargoFit.Feature.Pallets, declared)`. Przy `Unknown` lub `Incompatible` zwróć werdykt bez wyniku. Nie zmieniaj wejścia. Rozróżnij błędne dane i niewykonalność. Sprawdź identyfikatory, odwołania, zakresy i przepełnienia. Zachowaj kolejność zdarzeń, pozostałe remisy rozstrzygaj po ID ordinal. Czas w ciągłych minutach symulacji, przedziały `[od, do)`, masa w g, długość w mm, objętość w ml, kwoty w groszach. Parametry z danych fikcyjnego scenariusza, przykłady `WORKING_VALUE`.

D102 obejmuje PLN (w groszach), stałą cenę paliwa z ustawień, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedną firmę na profil i raport o północy symulacji. Bez zapisu gry, UI, skórek, ruchu AI, scen, świata, KTL, kierownic i migracji. Integracja osobno.

D107 obowiązuje dla wszystkich pozycji. Testy offline teraz, NUnit EditMode zbiorczo po scaleniu.

## B-10001 · Dobór kamieni w pary masowe · CurlingStonePairs

Dopasuj kamienie tego samego koloru i typu uchwytu w pary, których różnica masy nie przekracza podanego limitu w g. Zwróć pary i reszty każdego koloru. Nie łącz kamieni różnych kolorów ani uchwytów. Próba graniczna — Różnica masy dwóch kamieni dokładnie równa limitowi.

## B-10002 · Kompletacja uchwytów na tory · CurlingHandleSet

Według standardu mocowania zestaw komplety uchwytów lewy i prawy w dwóch barwach z dostępnych pudeł dla każdego toru. Podaj maksimum kompletów i reszty każdego typu. Próba graniczna — W jednym pudle brakuje pojedynczego uchwytu jednego koloru.

## B-10003 · Cięcie listew pod bloki startowe · CurlingHackCut

Z każdej listwy po odjęciu uszkodzonych końców wytnij całe odcinki na bloki startowe z rzazem wyłącznie między odcinkami. Zwróć sumę odcinków i braki do zamówienia. Próba graniczna — Ostatni odcinek kończy się dokładnie na krawędzi listwy.

## B-10004 · Przydział szczotek w kolejności zgłoszeń · CurlingBroomLots

Każdej drużynie w kolejności zgłoszeń wydaj szczotki wskazanej długości z pojedynczej najmniejszej wystarczającej partii. Zwróć numery partii i niedostarczone zgłoszenia. Próba graniczna — Odrzucone zgłoszenie pozostawia pełny stan dla kolejnej drużyny.

## B-10005 · Wypożyczalnia nakładek ślizgowych · CurlingSliderLoan

Z rezerwacji drużyn oblicz szczyt równoczesnych wypożyczeń dla każdego rozmiaru oraz dodatkowy zapas do dowozu ponad stan hali. Próba graniczna — Zwrot i wydanie w tej samej minucie symulacji.

## B-10006 · Woda do zraszania lodu · CurlingPebbleWater

Dla każdej hali zsumuj zapotrzebowanie sesji na wodę destylowaną w ml według klasy i zaokrąglij do pełnych kanistrów. Podaj nadmiar w ml. Próba graniczna — Dwie sesje w tej samej hali dzielą kanister, dwie hale nie mogą.

## B-10007 · Osłony boczne na tory · CurlingSheetSpan

Przydziel rozwijane osłony o przedziałach dopuszczalnej długości do torów rosnąco po długości, wybierając wolną pasującą z najniższym górnym limitem. Wypisz pary i braki. Próba graniczna — Najdłuższy tor wymaga jedynej uniwersalnej osłony.

## B-10008 · Pakowanie skrzyń z kamieniami · CurlingCrateBalance

Sprawdź podany przydział kamieni do gniazd skrzyni paletowej według średnicy, wysokości i łącznej masy z tarą. Zwróć wszystkie naruszenia z ID. Próba graniczna — Każdy kamień mieści się, ale tara przekracza limit skrzyni.

## B-10009 · Winda towarowa dla wózków · CurlingCartLift

Podziel kolejkę palet ze złożonymi wózkami serwisowymi na maksymalne kolejne partie do windy według masy i liczby miejsc. Wskaż pierwszy niemożliwy przewóz. Próba graniczna — Jedna paleta przekracza limit pustej windy.

## B-10010 · Okno rozładunku przy lodowisku · CurlingDockWindow

Z listy kursów wybierz najwcześniejszy przyjazd po zwolnieniu sprzętu z czasem na rozładunek i aklimatyzację kamieni przed startem meczu. Zwróć zapas minut. Próba graniczna — Aklimatyzacja kończy się dokładnie o starcie meczu.

## B-10011 · Otwarcie toru do gry · CurlingSheetRelease

Dla każdego toru wyznacz pierwszą minutę dostępności wszystkich wymaganych kategorii sprzętu po odbiorach częściowych. Dla niegotowych wypisz braki. Próba graniczna — Ostatnia dostawa domyka dwie kategorie jednocześnie.

## B-10012 · Kolejność rozładunku od tyłu · CurlingRearUnload

Sprawdź dostępność palet z naczepy rozładowywanej wyłącznie od tyłu (stos LIFO) dla zaplanowanych przystanków halowych. Wskaż pierwsze zablokowanie i ID palety. Próba graniczna — Dwie palety dla tego samego przystanku odblokowują dalszą dopiero po zdjęciu pierwszej.

## B-10013 · Awaryjny dowóz zapasowych kamieni · CurlingSpareStones

Z minutowego planu zużycia/wymiany i dostaw skrzyń policz pierwszy niedobór oraz minimalny dodatkowy zapas początkowy bez przerw w turze. Dostawy księguj przed pobraniem. Próba graniczna — Późniejsza dostawa nie usuwa wcześniejszej przerwy.

## B-10014 · Piecza nad zegarami meczowymi · CurlingTimerCustody

Porównaj manifest kompletów zegarów i oczekiwanych plomb ze zdarzeniami skanowania. Rozdziel braki, obce zestawy, niezgodności i zgodne odbiory. Identyczny skan pomiń, sprzeczny oznacz do kontroli. Próba graniczna — Powtórny skan z inną plombą unieważnia wcześniejszy zgodny odbiór.

## B-10015 · Raport dobowy turnieju · CurlingMidnightLedger

Pogrupuj opłacone kursy turnieju według hali i doby płatności (D102: raport o północy symulacji, PLN w groszach, stała cena paliwa z ustawień, stały klient po 3 udanych opłaconych dostawach, 1 profil = 1 firma). Zwróć liczbę kursów, przychód, koszty przypisane do tych kursów i saldo. Pomiń nieopłacone. Próba graniczna — Płatność dokładnie o północy należy do kolejnej doby.
