# S115 · Fala 120 · Turniej badmintona na Podlasiu

Gracz kompletuje palety dla hal, przerzuca sprzęt przed finałem i odbiera zwroty. Propozycja obejmuje niezależne modele dla dyspozytora. Wszystkie korzystają wyłącznie z biblioteki standardowej i istniejącego Gameplay/CargoFit.cs. Integracja z grą osobno.

Czysty C# w Game.Gameplay, typy pomocnicze zagnieżdżone. Przed operacją dla sprzętu na paletach wywołaj CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown lub Incompatible zwróć werdykt bez wyniku. Nie zmieniaj wejścia. Rozróżnij błędne dane i niewykonalność. Sprawdź identyfikatory, odwołania, zakresy i przepełnienia. Zachowaj kolejność zdarzeń, pozostałe remisy rozstrzygaj po ID ordinal. Czas w ciągłych minutach symulacji, przedziały [od, do), masa w g, długość w mm, kwoty w groszach. Parametry z danych fikcyjnego scenariusza, przykłady WORKING_VALUE.
D102 obejmuje PLN, stałą cenę paliwa z ustawień, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedną firmę na profil i raport o północy symulacji. Bez zapisu gry, UI, skórek, ruchu AI, scen, świata, KTL, kierownic i migracji. Integracja osobno.

D107 obowiązuje dla wszystkich pozycji. Testy offline teraz, NUnit EditMode zbiorczo po scaleniu.

## B-9601 · Wykładzina bez łączeń · ShuttleCourtRoll

Z każdej rolki po odjęciu uszkodzonych końców policz całe pasy na kort z rzazem tylko między pasami. Zwróć sumę i braki do zamówienia. Próba graniczna — Ostatni pas kończy się na krawędzi rolki.

## B-9602 · Słupki do podstaw · ShuttlePostPairs

Według standardu mocowania zestaw lewe i prawe słupki oraz dwie podstawy na kort. Podaj maksimum kompletów i reszty. Próba graniczna — Nieparzysta liczba podstaw jednego standardu.

## B-9603 · Siatki regulowane · ShuttleNetSpan

Przydziel siatki o przedziałach dopuszczalnej rozpiętości do kortów rosnąco po szerokości. Wybieraj wolną pasującą z najniższym górnym limitem. Wypisz pary i braki. Próba graniczna — Szerszy kort wymaga jedynej uniwersalnej siatki.

## B-9604 · Tubusy na mecze · ShuttleShuttleTubes

Dla każdej hali zsumuj zapotrzebowanie meczów według klasy lotek i zaokrąglij do pełnych tubusów. Podaj nadmiar sztuk. Próba graniczna — Dwa mecze dzielą tubus, dwie hale nie mogą.

## B-9605 · Rakiety na rozgrzewkę · ShuttleRacketLoan

Z rezerwacji grup oblicz szczyt równoczesnych wypożyczeń dla każdego rozmiaru i dodatkowy zapas do dowozu ponad stan hali. Próba graniczna — Zwrot i wydanie w tej samej minucie.

## B-9606 · Naciągi dla serwisu · ShuttleStringReel

Obsłuż listę napraw w kolejności zleceń. Każdy odcinek tnij z najkrótszej wystarczającej szpuli wskazanego typu. Zwróć reszty i pominięte naprawy. Próba graniczna — Dwie końcówki wystarczą tylko po połączeniu, które jest zabronione.

## B-9607 · Owijki w barwach drużyny · ShuttleGripLots

Każdej drużynie w kolejności zgłoszeń wydaj owijki z jednej najmniejszej wystarczającej partii jej koloru. Zwróć numery partii i niedostarczone zamówienia. Próba graniczna — Nieudana rezerwacja pozostawia pełny stan kolejnej drużynie.

## B-9608 · Kołyski na rolki · ShuttleRollCradle

Sprawdź podany przydział rolek do gniazd palety według średnicy, długości i łącznej masy z tarą. Zwróć wszystkie naruszenia z ID. Próba graniczna — Każda rolka pasuje, ale tara powoduje przekroczenie limitu.

## B-9609 · Krzesła sędziowskie · ShuttleChairLift

Podziel kolejkę palet ze złożonymi krzesłami na maksymalne kolejne partie do windy według masy i miejsc. Wskaż pierwszy niemożliwy przewóz. Próba graniczna — Jedna paleta przekracza limit pustej windy.

## B-9610 · Przerzut między halami · ShuttleHallRelay

Z listy kursów wybierz najwcześniejszy przyjazd po zwolnieniu sprzętu z czasem na załadunek i rozstawienie przed finałem. Zwróć zapas minut. Próba graniczna — Rozstawienie kończy się dokładnie o starcie finału.

## B-9611 · Otwarcie kortu · ShuttleCourtRelease

Dla każdego kortu wyznacz pierwszą minutę dostępności wszystkich wymaganych kategorii po odbiorach częściowych. Dla niegotowych wypisz braki. Próba graniczna — Ostatnia dostawa domyka dwie kategorie jednocześnie.

## B-9612 · Plomby na kartonach lotek · ShuttleTubeSeal

Porównaj manifest kartonów i oczekiwanych plomb ze skanami. Rozdziel braki, obce kartony, niezgodności i zgodne odbiory. Identyczny skan pomiń, sprzeczny oznacz do kontroli. Próba graniczna — Powtórny skan z inną plombą unieważnia odbiór.

## B-9613 · Awaryjny dowóz lotek · ShuttleReserveRun

Z minutowego planu zużycia i dostaw tubusów policz pierwszy niedobór oraz minimalny dodatkowy stan początkowy bez przerw w grze. Dostawy księguj przed zużyciem. Próba graniczna — Późniejszy dowóz nie usuwa wcześniejszej przerwy.

## B-9614 · Klatki na sprzęt powrotny · ShuttleReturnCages

Na kolejnych przystankach najpierw wyładuj pełne klatki, potem zabierz zwroty, licząc miejsca na stosy pustych według typu i limitu piętrzenia. Wskaż pierwszy brak miejsc. Próba graniczna — Jedna dodatkowa pusta klatka zaczyna nowy stos.

## B-9615 · Rozliczenie futerałów · ShuttleCaseBond

Z wykazu wydanych futerałów i końcowych protokołów zwrotu policz zwrot kaucji i zatrzymaną kwotę według ID. Potrącenie ogranicz do kaucji, za brak zatrzymaj całość. Próba graniczna — Koszt uszkodzenia przewyższa kaucję jednego futerału.
