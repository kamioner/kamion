# S84 · Fala 89 · Kino objazdowe na Podlasiu

Propozycja dla lidera. Dyspozytor dobiera wyposażenie do placu, planuje rozładunek przed zmrokiem i odbiera sprzęt po pokazie. B-6501–6505 opisują kompletację, B-6506–6508 załadunek i dostęp, B-6509–6512 harmonogram i zmianę miejsca, B-6513–6515 powrót i wynik kursu. Wszystkie modele są niezależne. MODEL zastąp nazwą z nagłówka. Integracja z grą pozostaje osobnym zadaniem.

Model Game.Gameplay.MODEL ma być czystym C# z typami zagnieżdżonymi. Kurs paletowy wymaga CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown lub Incompatible zwróć werdykt bez wyniku operacji. Poza CargoFit używaj tylko biblioteki standardowej. Dane wejściowe przekazuje wywołujący. Bez zależności od innych kart i modyfikacji wejść. Odróżnij błędne dane od niewykonalności. Kontroluj ID, powielone definicje, zakresy i przepełnienia. Zachowaj kolejność zdarzeń. Pozostałe remisy rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i ciągłe minuty symulacji. Okna [od, do) pozwalają zakończyć obsługę na granicy. Parametry z danych, przykłady WORKING_VALUE.

D102 obowiązuje w całej fali. PLN, stała cena paliwa z danych, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedna firma na profil i raport o północy symulacji. Bez zapisu gry, UI, AI, świata, KTL, kierownic i migracji. D107 wymaga testów offline i przygotowania NUnit EditMode do zbiorczego odbioru.

## B-6501 · Dobór ekranu · CinemaScreen

Wybierz największą powierzchnię ekranu mieszczącego się w polu montażu i zgodnego z proporcją filmu przez iloczyny krzyżowe. Sprawdź równą szerokość i błędną proporcję.

## B-6502 · Miejsce na projektor · CinemaThrow

Dla szerokości obrazu i przedziału współczynnika projekcji w tysięcznych wyznacz całkowite odległości w mm po przecięciu z zakresem placu. Zaokrąglaj do wnętrza. Sprawdź pojedynczą pozycję i pusty wynik.

## B-6503 · Segmenty ramy · CinemaFrame

Znajdź najmniej segmentów z ograniczonego magazynu do dokładnego złożenia jednej belki bez docinania. Przy remisie wybierz leksykograficznie pierwszy posortowany zestaw ID. Sprawdź przypadek, gdy najdłuższy element blokuje rozwiązanie.

## B-6504 · Krzesła dla widzów · CinemaSeats

Oblicz liczbę stosów do dowozu po odjęciu sprawnych miejsc lokalnych od rezerwacji i rezerwy. Zwróć też liczbę krzeseł w ostatnim stosie. Sprawdź pełny stos i brak dowozu.

## B-6505 · Skrzynie na optykę · CinemaCases

Przydziel każdemu obiektywowi osobną zgodną skrzynię według list ID, maksymalizując liczbę par przez ścieżki powiększające. Przetwarzaj ID rosnąco. Wypisz braki. Sprawdź konieczność zmiany pierwszej pary.

## B-6506 · Wysokość palety z fotelami · CinemaStack

Wyznacz największą liczbę wsuwanych foteli w jednym stosie z wysokości pierwszego, przyrostu kolejnych, tary palety, masy fotela, wysokości palety i limitów brutto oraz wysokości. Wskaż ograniczenia następnej sztuki. Sprawdź remis limitów.

## B-6507 · Dostęp do sprzętu · CinemaUnload

Dla niezależnych rzędów palet od drzwi w głąb zwróć ID wszystkich wcześniejszych przeszkód przed ostatnią paletą każdego rzędu potrzebną na bieżącym postoju. Pomiń palety zdejmowane tutaj. Sprawdź wspólną przeszkodę liczoną raz.

## B-6508 · Wjazd skrzyni na windę · CinemaRamp

Sprawdź każdą skrzynię osobno względem prostokąta platformy po odjęciu marginesów z każdej strony i limitu masy brutto. Preferuj ustawienie proste, obrót o ćwierć obrotu tylko za zgodą z danych. Sprawdź styk i przekroczenie masy mimo obrotu.

## B-6509 · Termin rozstawienia kina · CinemaSetup

Z grafu zależności czynności montażu i ich czasów przy nieograniczonej równoległości wyznacz najwcześniejszą gotowość od przyjazdu oraz zapas do seansu. Sprawdź równoległe gałęzie, cykl i nieznanego poprzednika.

## B-6510 · Okno na pokaz · CinemaSlot

Znajdź najwcześniejszy start całego seansu po gotowości i zmroku w godzinach dostępności placu po odjęciu rezerwacji. Scal nakładające się blokady. Sprawdź zakończenie na granicy i seans przez północ.

## B-6511 · Przeniesienie pokazu · CinemaRain

Po zamknięciu placu wybierz salę z wystarczającą liczbą miejsc i zgodnym formatem ekranu, do której można dojechać i zakończyć montaż przed seansem lub w chwili startu. Minimalizuj czas dojazdu. Sprawdź bliższą zbyt małą salę.

## B-6512 · Kolejność objazdu · CinemaCircuit

Porównaj oba porządki dostawy z bazy do dwóch kin i powrotu po skierowanych czasach przejazdu, z oczekiwaniem i pełną obsługą w oknach. Wybierz wcześniejszy powrót. Sprawdź brak jednej relacji i niewykonalność obu tras.

## B-6513 · Odbiór po seansach · CinemaPickup

Dla kolejnych pokazów na jednym placu wyznacz najwcześniejsze rozpoczęcie odbioru po końcu ostatniego filmu, demontażu i przyjeździe auta. Zwróć oczekiwanie oraz sprawdź koniec załadunku względem zamknięcia bramy. Sprawdź opóźnienie ostatniego pokazu.

## B-6514 · Zwrot zestawów kinowych · CinemaInventory

Porównaj manifest numerowanych elementów każdego zestawu ze skanami w bazie. Wypisz zestawy kompletne, brakujące elementy według zestawu, obce i powtórzone numery. Sprawdź powtórkę zamiast brakującego kabla i sprzeczne manifesty.

## B-6515 · Wynik trasy kinowej · CinemaMargin

Od frachtu za unikalne potwierdzone postoje odejmij koszt paliwa w ml po cenie gr/l zaokrąglony raz do grosza w górę od połowy oraz opłaty parkingowe. Zwróć składniki i wynik bez księgowania. Sprawdź stratę, duplikat postoju i pół grosza.
