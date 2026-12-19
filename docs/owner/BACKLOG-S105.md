# S105 · Biblioteka w drodze po Podlasiu

Fala 110. Kierowca rozwozi zamówione książki między filiami, odbiera zwroty i rozlicza kurs. Fikcyjny scenariusz, parametry z danych (WORKING_VALUE). Każdy model przyjmuje własne dane i sprawdza CargoFit.Feature.Pallets przez CargoFit.Check. Tylko Compatible pozwala wykonać operację. D102–D107 obowiązują. Integracja z grą osobno.

| Karta | Model i cel | Wynik | Próba graniczna |
|---|---|---|---|
| B-8601 | LibraryRunHold · Rezerwacje czytelników | Przydziel dostępne egzemplarze tytułu według czasu zgłoszenia i ID, zwróć kolejkę oczekujących. | Dwie osoby czekają na ostatni egzemplarz. |
| B-8602 | LibraryRunSeries · Komplet tomów | Z manifestu wybierz po jednym egzemplarzu każdego wymaganego tomu serii. Wypisz brakujące tomy i nadwyżki. | Dublet nie zastępuje brakującego tomu. |
| B-8603 | LibraryRunSpine · Książki w skrzyni | Układaj książki w kolejności grzbietów w jednym rzędzie. Otwórz kolejną skrzynię po przekroczeniu szerokości lub masy netto. Zwróć podział albo ID zbyt dużej książki. | Suma grubości równa szerokości wnętrza. |
| B-8604 | LibraryRunBranch · Palety dla filii | Grupuj pełne skrzynie według filii i dziel w kolejności manifestu na palety według limitu sztuk i masy brutto z tarą. Zwróć listy i masy lub odmowę. | Sama tara powoduje przekroczenie limitu. |
| B-8605 | LibraryRunAccess · Dostęp do palet | Porównaj kolejność palet od drzwi z trasą. Przed każdym postojem policz obce palety do czasowego wyjęcia przed ostatnią paletą tej filii, po czym odtwórz ich kolejność. | Dwie palety filii rozdziela obca paleta. |
| B-8606 | LibraryRunSlot · Okno przy bibliotece | Znajdź najwcześniejszy nieprzerwany rozładunek po przyjeździe w godzinach pracy poza zajętymi przedziałami. Podaj oczekiwanie albo brak miejsca. | Koniec rozładunku przy początku blokady. |
| B-8607 | LibraryRunDelay · Opóźnienie na trasie | Przejdź zadane odcinki od godziny wyjazdu. Czekaj na otwarcie, pomijaj obsługę niemieszczącą się w oknie i podaj czasy oraz pominięte filie. | Pominięcie pierwszej filii pozwala obsłużyć następną. |
| B-8608 | LibraryRunDetour · Dodatkowy odbiór | Wstaw odbiór między sąsiednie postoje ustalonej trasy według macierzy minut. Wybierz najmniejszy przyrost jazdy mieszczący się w rezerwie, potem najwcześniejszą lukę. Zwróć lukę albo odmowę. | Dwie luki dają taki sam przyrost. |
| B-8609 | LibraryRunSeal · Odbiór zamkniętych skrzyń | Porównaj plomby z manifestu z odczytami według ID skrzyni. Rozdziel zgodne, naruszone, brakujące i obce skrzynie. | Zamienione plomby dwóch skrzyń. |
| B-8610 | LibraryRunScan · Przyjęcie egzemplarzy | Porównaj skany książek z listą dla filii. Zwróć przyjęte ID, braki, obce ID i liczbę ponownych skanów bez podwójnego przyjęcia. | Powtórzony skan obcego egzemplarza. |
| B-8611 | LibraryRunRedirect · Zmiana miejsca odbioru | Przenieś wskazane rezerwacje z zamkniętej filii do zastępczej tylko gdy cały zestaw mieści się w wolnych skrytkach. Zwróć nowy przydział albo zachowaj pierwotny. | Brakuje jednej skrytki. |
| B-8612 | LibraryRunReturn · Zwroty między filiami | Zgrupuj zwrócone egzemplarze po filii właściciela, oddziel lokalne i wypisz trasę zwrotną według zadanej kolejności odwiedzin, pomijając puste postoje. | Wszystkie zwroty są lokalne. |
| B-8613 | LibraryRunSwap · Wymiana skrzyń | Na każdym postoju odejmij wydawane skrzynie, potem dodaj odbierane. Wyznacz szczyt zajętości z uwzględnieniem startu i pierwszy postój przekraczający pojemność. | Pełny pojazd wymienia tyle samo skrzyń. |
| B-8614 | LibraryRunRepair · Przesyłka do introligatorni | Z uszkodzonych egzemplarzy wybierz do wysyłki najpierw zarezerwowane, potem najdłużej oczekujące. Pomijaj niemieszczące się w pozostałym limicie masy, zwróć obie listy. | Ciężki pierwszy tom nie blokuje lżejszego. |
| B-8615 | LibraryRunReceipt · Rozliczenie kursu bibliotecznego | Zsumuj stawki w groszach za potwierdzone skrzynie z manifestu według filii i łącznie. Powtórne potwierdzenie ignoruj, obce ID odrzuć. Zwróć też nierozliczone skrzynie bez księgowania. | Ostatnie potwierdzenie jest duplikatem. |
