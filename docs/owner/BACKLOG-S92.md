# S92 · Fala 97 · Dostawy wyposażenia na podlaski zlot balonów

Propozycja dla lidera. Gracz dowozi palety dla ekip, reaguje na zmianę placu i odbiera wyposażenie. Zakres obejmuje logistykę naziemną. Każdy model działa samodzielnie. Integracja z grą pozostaje osobnym krokiem. MODEL oznacza nazwę z nagłówka.

Model Game.Gameplay.MODEL ma być czystym C# z typami zagnieżdżonymi. Kurs paletowy wymaga CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown lub Incompatible zwróć werdykt bez wyniku operacji. Poza CargoFit używaj tylko biblioteki standardowej. Dane wejściowe przekazuje wywołujący. Bez zależności od innych kart i modyfikacji wejść. Odróżnij błędne dane od niewykonalności. Kontroluj ID, powielone definicje, zakresy i przepełnienia. Zachowaj kolejność zdarzeń. Pozostałe remisy rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i ciągłe minuty symulacji. Okna [od, do) pozwalają zakończyć obsługę na granicy. Parametry z danych, przykłady WORKING_VALUE.

D102 obowiązuje w całej fali. PLN, stała cena paliwa z danych, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedna firma na profil i raport o północy symulacji. Bez zapisu gry, UI, AI, świata, KTL, kierownic i migracji. D107 wymaga testów offline i przygotowania NUnit EditMode do zbiorczego odbioru.

## B-7301 · Komplety ekip · BalloonMeetTeams

Dla każdej ekipy porównaj wykaz skrzyń z manifestem palety. Wypisz braki i obce skrzynie. Sprawdź zamianę dwóch identycznie licznych kompletów.

## B-7302 · Maty na plac · BalloonMeetMats

Pokryj prostokąt matami jednego rozmiaru bez cięcia, z dopuszczonym występem poza obrys. Wybierz mniej sztuk z dwóch jednolitych orientacji i podaj niedobór. Sprawdź resztę jednego mm i remis bez obrotu.

## B-7303 · Podstawy pod kosze · BalloonMeetBaskets

Dobierz najmniejszą wolną podstawę mieszczącą obrys kosza i wymagany luz z każdej strony. Zezwól na obrót o ćwierć obrotu. Porównuj pola podstaw. Sprawdź ścisłe dopasowanie i brak miejsca po doliczeniu luzu.

## B-7304 · Sektory oznakowania · BalloonMeetBanners

Wydaj po jednej tablicy dla każdego aktywnego sektora według kodu i wersji planu. Oddziel nieaktualne egzemplarze od nadwyżek. Sprawdź sektor zamknięty i dwie wersje jednego kodu.

## B-7305 · Pokrowce powłok · BalloonMeetSleeves

Przypisz w kolejności zgłoszeń najkrótszy dostępny pokrowiec o wymaganej szerokości lub szerszy i dostatecznej długości. Zużyj sztukę raz. Sprawdź konkurencję o ostatni pokrowiec i zbyt wąski zamiennik.

## B-7306 · Wjazd obsługi · BalloonMeetGate

Wyznacz najwcześniejszy wolny przedział na pełną odprawę ciężarówki w oknie bramy. Scal zajęte okresy i zwróć czas oczekiwania od przyjazdu. Sprawdź styk rezerwacji i zbyt krótką lukę.

## B-7307 · Przeniesienie zlotu · BalloonMeetRoute

Po zmianie placu zastąp cel wyłącznie niewydanych palet wskazanej imprezy. Zwróć listę zmienionych ID i wydanych palet wymagających kontaktu. Sprawdź ponowienie dyspozycji i inną imprezę na tym samym placu.

## B-7308 · Dostęp do palet · BalloonMeetDeck

Dla niezależnych rzędów od drzwi w głąb policz palety innych ekip wymagające tymczasowego wyjęcia przed wydaniem wszystkich palet jednej ekipy. Wskaż blokady raz na pozycję. Sprawdź przeplatanie i pusty rząd.

## B-7309 · Dostawa przed pokazem · BalloonMeetWindows

Od godziny pokazu odejmij czas przygotowania i rozładunku. Wybierz najpóźniejszy możliwy początek rozładunku w dostępnych oknach po przyjeździe. Sprawdź pokaz po północy oraz spóźnienie o minutę.

## B-7310 · Walizki radiowe · BalloonMeetRadios

Porównaj numery urządzeń w zaplombowanych walizkach z listą przydziałów ekip. Wypisz braki i błędne przydziały osobno od walizek z zerwaną plombą, których zawartości nie zaliczaj. Sprawdź powtórzony numer i brak plomby.

## B-7311 · Kursy na zaplecze · BalloonMeetShuttle

Dziel kolejkę niepodzielnych palet na kolejne kursy bez zmiany kolejności. Zamknij kurs po wyczerpaniu miejsc lub gdy następna paleta przekroczyłaby limit masy. Sprawdź dokładny limit i pojedynczą zbyt ciężką paletę.

## B-7312 · Odwołanie pokazu · BalloonMeetRecall

Na podstawie kolejnych zdarzeń załadunku, wydania i zwrotu ustal w chwili odwołania, które skrzynie pozostają w aucie, a które odebrać od ekip. Sprawdź zwrot przed wydaniem i zdarzenia w tej samej minucie.

## B-7313 · Odbiór mokrych mat · BalloonMeetDrying

Grupuj zwijane maty do zwrotu osobno według stanu suche lub mokre i właściciela. Oblicz liczbę stojaków przy pojemności z danych dla każdego stanu. Sprawdź niepełne grupy i nieznany stan.

## B-7314 · Kaucje za stojaki · BalloonMeetDeposit

Rozlicz w groszach pobrane kaucje po ID stojaka. Zwrócone bez szkody zwalniają kaucję, uszkodzone czekają na ocenę, pozostałe są otwarte. Sprawdź sumę kontrolną, podwójny zwrot i obce ID.

## B-7315 · Rozliczenie zaplecza · BalloonMeetInvoice

Za każdą ekipę policz należność z przyjętych palet według taryfy i jednorazową dopłatę za potwierdzony drugi plac tylko przy dostawie tam. Sprawdź kilka potwierdzeń na drugim placu i same odmowy. Bez księgowania.
