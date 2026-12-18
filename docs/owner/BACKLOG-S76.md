# S76 · Fala 81 · Dostawy do kręgielni na Podlasiu

Propozycja kursu przed otwarciem sali. Gracz kompletuje wyposażenie, planuje rozładunek między turniejami i odbiera zwroty. Wszystkie karty można rozwijać równolegle. Podłączenie do rozgrywki pozostaje osobnym etapem.

Każdy model działa w Game.Gameplay na własnych danych wejściowych. Dla tego kursu paletowego wywołaj CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown lub Incompatible zwróć werdykt bez wyniku operacji. Poza CargoFit używaj tylko biblioteki standardowej i typów zagnieżdżonych. Zachowaj kolejność wejścia tam, gdzie ma znaczenie, remisy rozstrzygaj po ID ordinal. Nie modyfikuj wejść. Rozróżnij błędne dane i niewykonalność. Sprawdź brakujące ID, powielone definicje, zakresy i przepełnienie. Parametry z danych, przykłady WORKING_VALUE. Używaj całkowitych mm, g, groszy i minut symulacji na ciągłej osi. Przedziały czasu [od, do).

D102 zachowuje PLN, stałą cenę paliwa z danych, nowe oferty stałego klienta po 3 opłaconych dostawach, jedną firmę na profil i raport o północy symulacji. Bez zapisu salda, integracji UI, AI, świata, KTL, kierownic i migracji. D107 przewiduje testy offline oraz zbiorczy odbiór Unity.

## B-5701 · Dobór kręgli do torów (LanePinSets)

Z zapasu według serii wydaj pełne zestawy po zadanej liczbie sztuk w kolejności torów. Tor wymaga konkretnej serii. Przy braku zostaw zapas dla następnego toru i pokaż niedobór. Sprawdź dwie niepełne serie dające łącznie pełny zestaw.

## B-5702 · Kule dla grup (LaneBallMix)

Do rezerwacji dobierz po jednej kuli z domkniętego zakresu mas. Przetwarzaj grupy według rosnącej górnej granicy i bierz najlżejszą pasującą sztukę. Pokaż nieobsłużone osoby. Sprawdź nakładające się zakresy i zakaz ponownego użycia kuli.

## B-5703 · Pary butów na otwarcie (LaneShoePairs)

Paruj lewe i prawe buty tego samego modelu i rozmiaru według ID. Wydaj zamówione pary, wypisz pozostałe sztuki i braki. Sprawdź nadmiar lewych butów oraz dwa modele o tym samym rozmiarze.

## B-5704 · Listwy do rynien (LaneRailCuts)

Dla kolejnych odcinków wybierz najkrótszą dostępną listwę mieszczącą cięcie i rzaz. Przy dokładnym dopasowaniu nie ma rzazu. Odłóż użyteczną resztę do puli. Pokaż odpad i niewykonane cięcia. Sprawdź ponowne użycie reszty i brak miejsca na rzaz.

## B-5705 · Skrzynie z kulami (LaneCrateSlots)

Rozmieść kule w kolejności skanowania w pierwszym wolnym gnieździe o wystarczającej średnicy i nośności, bez przekroczenia masy brutto skrzyni z tarą. Zwróć przypisania i odmowy. Sprawdź dokładny limit i ciężką kulę blokowaną tylko przez tarę.

## B-5706 · Napędy dla par torów (LanePairDrive)

Dla zadanych par torów sprawdź obecność lewego i prawego napędu zgodnej rewizji z tym samym kodem pary. Zwróć pary gotowe i przyczyny blokad. Sprawdź dwie lewe sztuki, obcą rewizję i przypisanie jednego napędu do dwóch par.

## B-5707 · Załadunek pod tylną rampę (LaneDockOrder)

Dla każdej kolumny palet od drzwi do przodu porównaj kolejność postojów z planem dostaw. Dla pierwszej zablokowanej palety wskaż wszystkie stojące przed nią z późniejszym postojem. Sprawdź równy postój i niezależną sąsiednią kolumnę.

## B-5708 · Winda towarowa kręgielni (LaneServiceLift)

Podziel kolejkę palet na kolejne kursy windy według liczby miejsc i udźwigu po odjęciu masy wózka. Nie zmieniaj kolejności. Paletę niemożliwą do przewozu osobno odłóż i kontynuuj. Sprawdź pełną kabinę i zbyt ciężką pierwszą paletę.

## B-5709 · Rozładunek między turniejami (LaneQuietWindow)

Znajdź najwcześniejszą ciągłą przerwę od przyjazdu do zamknięcia rampy na całą obsługę poza blokadami turniejowymi. Zwróć start i czas oczekiwania lub brak miejsca. Sprawdź zagnieżdżone blokady i lukę dokładnie na czas obsługi.

## B-5710 · Droga skrzyni na zaplecze (LaneDoorRoute)

Dla prostych przejść o zadanym świetle sprawdź szerokość i wysokość skrzyni w pionie. Obrót podstawy o ćwierć obrotu możliwy tylko przed pierwszym przejściem i w oznaczonych zatokach. Zwróć minimalną liczbę obrotów od pozycji wyjściowej lub pierwszą blokadę. Sprawdź zakaz obrotu i równość wymiarów.

## B-5711 · Odbiór wyposażenia toru (LaneScanHandover)

Porównaj skany z listą numerów seryjnych dla wskazanej kręgielni i toru. Oddziel brakujące sztuki, pomyłki toru, obce numery i ponowne skany. Sprawdź, że powtórzenie nie uzupełnia braku i cudzy skan nie zamyka dostawy.

## B-5712 · Wymiana uszkodzonych części (LaneSpareSwap)

Dla kolejnych zgłoszeń uszkodzenia przydziel pierwszą wolną część z uporządkowanej listy dopuszczonych zamienników według kodu i rewizji. Pokaż zużyte numery i otwarte zgłoszenia. Sprawdź dwóch chętnych na jedną część oraz powtórkę tego samego zgłoszenia bez podwójnego wydania.

## B-5713 · Powrót pustych pojemników (LaneEmptyNest)

Zagnieżdżaj puste pojemniki osobno według typu. Pierwszy ma pełną wysokość, każdy następny dodaje skok. Wyznacz minimalną liczbę stosów przy limicie wysokości i sztuk, wypisz wysokości. Sprawdź pojedynczy za wysoki pojemnik i niepełny ostatni stos.

## B-5714 · Zwrot zużytych napędów (LaneCoreCredit)

Przypisz zwrócone napędy do wydanych numerów wymiany w obrębie jednej firmy. Nalicz zwrot kaucji tylko raz za zgodny typ przyjęty do terminu włącznie. Podaj należność i nierozliczone wymiany. Sprawdź obcą firmę, drugą próbę i przyjęcie minutę po terminie.

## B-5715 · Premia za otwarcie sali (LaneOpeningFee)

Dla każdego obiektu ustal moment gotowości jako najpóźniejszy odbiór spośród pierwszych ważnych odbiorów wymaganych torów. Przy komplecie do godziny otwarcia włącznie przyznaj jedną premię z umowy. Zwróć braki i sumę premii. Sprawdź powtórne odbiory, pustą listę wymagań i otwarcie po północy.
