# S69 · Fala 74 · Dostawy na sezonowe lodowiska Podlasia

Propozycja do akceptacji lidera. Gracz kompletuje wyposażenie, dowozi je przed otwarciem i odbiera po sezonie. Każdy model przyjmuje własne dane kursu paletowego i zwraca wynik do późniejszego wykorzystania w dyspozytorni. Kolejność opisuje przebieg sezonu. Wszystkie karty można wykonać równolegle.

D102–D107 obowiązują. Jedyny wspólny kod do odczytu to Game.Gameplay.CargoFit. Parametry z danych, przykłady WORKING_VALUE. Bez integracji scen, widoków i zapisu. Testy offline, Unity zbiorczo.

## B-5001 · Ile płyt zabrać na taflę?

`RinkDeck` — Dla prostokąta policz rzędy i kolumny pełnych płyt z zaokrągleniem w górę. Porównaj dwa jednolite kierunki ułożenia, wybierz mniej płyt, przy remisie bez obrotu. Podaj powierzchnię odpadów. Sprawdź wymiar większy o mm i zakaz obrotu.

## B-5002 · Bandy między bramkami

`RinkBoards` — Od boków odejmij rozłączne otwory pod bramki opisane pozycją i szerokością. Każdy pozostały odcinek wypełnij dokładnie modułami dwóch długości przy minimalnej liczbie sztuk. Nie łącz reszt przez otwór. Sprawdź styk bramek i przypadek, gdy największy moduł blokuje rozwiązanie.

## B-5003 · Czy starczy łączników?

`RinkClamps` — Z listy kolejnych typów band połącz sąsiadów zgodnie z kierunkową tabelą złączy. Zamknij wyłącznie pętle, dla otwartych ciągów dolicz końcówki. Porównaj sumy z magazynem i pokaż braki. Sprawdź odwróconą parę i pojedynczy segment.

## B-5004 · Maty na dojścia do szatni

`RinkMats` — Każde dojście wymaga jednego pasa bez łączeń. Tnij rolki jednej szerokości w kolejności zamówienia z najkrótszej wystarczającej reszty. Zwróć przypisania i reszty albo pierwszy brak. Sprawdź dokładne wyczerpanie i rozdrobniony zapas.

## B-5005 · Rozmiary łyżew dla wypożyczalni

`RinkSkates` — Wyznacz szczyt równoczesnych rezerwacji par dla każdego rozmiaru z czasem przygotowania po zwrocie. Odejmij sprawny stan miejscowy i wystaw listę dowozu. Sprawdź ponowne użycie w minucie gotowości i brak zamiany rozmiarów.

## B-5006 · Szafki przez wejście techniczne

`RinkLockers` — Dla każdej skrzyni w pozycji pionowej sprawdź oba ustawienia podstawy w kolejnych prostokątnych prześwitach o podanej szerokości i wysokości. Obrót wolno zmieniać tylko w oznaczonych strefach między nimi. Podaj pierwszą blokadę. Sprawdź równość wymiarów i zakaz przechyłu.

## B-5007 · Skrzynie na palecie zwrotnej

`RinkCrates` — Rozmieść jednakowe skrzynie w regularnej siatce bez mieszania orientacji. Wybierz pojemniejszy obrót, ogranicz warstwy wysokością, limitem piętrzenia oraz masą brutto z tarą. Podaj liczbę palet i masę ostatniej. Sprawdź zerową pojemność i pełną ostatnią paletę.

## B-5008 · Kolejność rozładunku przy trzech obiektach

`RinkStops` — Dla zadanej trasy i stosów palet dostępnych tylko od góry zdejmuj kolejne dostawy bez przekładania. Zwróć pierwszą zasłoniętą paletę i ID przeszkody albo sekwencję rozładunku. Sprawdź dwa stosy i kilka palet dla jednego postoju.

## B-5009 · Wjazd na plac między zajęciami

`RinkYard` — Z okien dostępności placu odejmij sumę blokad zajęć. Znajdź najwcześniejszy ciągły pobyt od przyjazdu obejmujący wjazd, rozładunek i wyjazd. Sprawdź nakładające się blokady i lukę krótszą o minutę.

## B-5010 · Ekipa do przenoszenia band

`RinkCrew` — Wyznacz najwcześniejszy przedział po przyjeździe, w którym stale dostępna jest wymagana liczba osób. Zmiany mogą się zastępować, tej samej osoby nie licz dwukrotnie. Zwróć czas oczekiwania. Sprawdź zmianę bez przerwy i minutowy niedobór.

## B-5011 · Czy na zapleczu zmieszczą się palety?

`RinkBuffer` — Z początkowego stanu, dostaw i pobrań do montażu policz szczyt zajętości i pierwsze naruszenie pojemności lub brak zapasu. Przy jednym czasie pobrania przed dostawami. Sprawdź zwolnienie ostatniego miejsca i pobranie z pustego placu.

## B-5012 · Która dostawa opóźnia otwarcie?

`RinkOpening` — Dla wymaganych zestawów znajdź chwilę skompletowania z częściowych dostaw i dodaj osobne czasy równoległego montażu. Podaj najpóźniejszą gotowość, wszystkie krytyczne zestawy i spóźnienie względem otwarcia. Sprawdź nadmiar po skompletowaniu oraz brak części.

## B-5013 · Wymiana uszkodzonych modułów

`RinkExchange` — Rozlicz zgłoszenia wymiany po numerze seryjnym i wariancie. Przydziel sprawny zamiennik tego samego wariantu z najniższym ID, tylko raz. Powtórzenie identycznego zgłoszenia pomiń, sprzeczne odrzuć. Pokaż listę odbioru przy wymianie i niezrealizowane zgłoszenia.

## B-5014 · Zwrot wypożyczonych stojaków

`RinkRent` — Dopasuj zwroty do wydanych stojaków po ID, nalicz z danych opłatę za każdy rozpoczęty okres po terminie i tolerancji, do limitu na sztukę. Brak zwrotu wykaż osobno bez finalnej opłaty. Sprawdź granicę tolerancji i podwójny zwrot.

## B-5015 · Czy warto odebrać puste skrzynie w drodze powrotnej?

`RinkBackhaul` — Porównaj bezpośredni powrót z objazdami przez magazyn skrzyń. Odrzuć przekroczenie czasu lub ładowności. Od wynagrodzenia odejmij różnicę kosztów paliwa i opłat drogowych względem powrotu. Paliwo licz z ml na cały wariant i groszy za litr, zaokrąglaj do grosza połówki w górę. Przy braku dodatniego zysku wybierz powrót. Sprawdź zerowy zysk i remis objazdów.
