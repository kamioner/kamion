# S107 · Fala 112 · Mapy wypukłe dla szkół Podlasia

Propozycja serii kursów z paletami paneli edukacyjnych. Gracz kompletuje mapy, pilnuje rozładunku przed lekcją i zabiera kasety do pracowni. Każdy model jest niezależny. Integracja z grą osobno. D107 przewiduje testy offline oraz zbiorczy odbiór w Unity.

Modele czystego C# w Game.Gameplay, typy pomocnicze zagnieżdżone. Jedyna zależność poza biblioteką standardową to game/Assets/_Project/Gameplay/CargoFit.cs tylko do odczytu. Najpierw CargoFit.Check(CargoFit.Feature.Pallets, declared). Dla Unknown i Incompatible zwróć werdykt bez wykonania operacji. Dane dostarcza wywołujący, bez zmian wejścia i bez odwołań do innych kart. Rozróżnij błędne dane i niewykonalność. Sprawdź zakresy, ID, referencje i przepełnienia. Remisy ID ordinal. Jednostki mm, g, ciągłe minuty symulacji, okna [od, do). Koniec na granicy dozwolony. Parametry fikcyjnych zleceń z danych, przykłady WORKING_VALUE.

D102 obejmuje PLN, stałą cenę paliwa z danych, nowe oferty klienta po 3 udanych opłaconych dostawach, jedną firmę na profil i raport o północy symulacji. Bez zapisu gry, UI, AI, KTL, kierownic, generacji świata i migracji danych.

## B-8801 · Wydanie dla szkoły · ReliefMapEdition

Z zamówienia na prostokątną siatkę paneli i stanów magazynu wybierz najwyższy numer wydania pokrywający wszystkie pola. Zwróć ID paneli wierszami, przy wielu kopiach wybierz najmniejsze ID.

Próba graniczna — Nowszej wersji brakuje narożnika, starsza jest kompletna.

## B-8802 · Legenda do każdej mapy · ReliefMapKey

Przydziel każdej mapie osobną planszę legendy zgodną z listą dozwolonych kodów. Zwróć największe skojarzenie i ID map bez legend. Przeszukuj mapy i kandydatów rosnąco po ID, stosuj ścieżki powiększające.

Próba graniczna — Pierwsza mapa przyjmie obie legendy, druga tylko pierwszą.

## B-8803 · Kontrola styków przed załadunkiem · ReliefMapSeams

Dla pełnej siatki porównaj profile sąsiednich krawędzi. Próbki zapisano zgodnie z ruchem wskazówek zegara, więc odwróć drugi profil. Wypisz pary z różną liczbą próbek lub różnicą wysokości ponad tolerancję z danych.

Próba graniczna — Asymetryczne profile pasują dopiero po odwróceniu, różnica równa tolerancji przechodzi.

## B-8804 · Ochrona wypukłości · ReliefMapSpacer

Dla stosu płyt dobierz nad każdą najniższą dostępną ramkę mieszczącą relief i zadany luz. Zapasy rozmiarów nieograniczone. Zsumuj grubości podłoży i ramek, porównaj z wnętrzem skrzyni. Rozróżnij brak rozmiaru i brak miejsca.

Próba graniczna — Ostatnia ramka pod pokrywą zmienia wynik.

## B-8805 · Podział na kasety · ReliefMapRack

Podziel uporządkowane panele na najmniej niepustych kolejnych grup mieszczących się w jednakowych kasetach według limitu masy i grubości. Wypełniaj do pierwszego przekroczenia, zwróć zakresy indeksów i wolne miejsce.

Próba graniczna — Pojedynczy panel przekracza tylko limit masy.

## B-8806 · Przejazd wózka z kasetą · ReliefMapDoor

Dla każdego wejścia szkoły sprawdź ciąg prostokątnych prześwitów. Kaseta stoi pionowo, jedna orientacja podstawy na całą drogę. Zwróć wejścia i dopuszczalne orientacje według szerokości i wysokości, bez modelowania zakrętów.

Próba graniczna — Kaseta mieści się dokładnie po obrocie podstawy.

## B-8807 · Dostęp do palet · ReliefMapAccess

Dla stosów podanych od góry i listy przystanków zdejmij palety danego odbiorcy aż do najgłębszej jego palety, odkładając blokujące do bufora. Przywróć kolejność pozostałych po każdym stosie. Podaj szczyt bufora i liczbę ruchów blokujących w obie strony.

Próba graniczna — Ta sama paleta przeszkadza w dwóch szkołach.

## B-8808 · Przekazanie przed lekcją · ReliefMapVisit

Z czasu przyjazdu, okien obecności opiekuna i przerw między zajęciami znajdź najwcześniejszy wspólny ciągły termin rozładunku i sprawdzenia mapy. Scal stykające się przedziały każdego zbioru. Podaj start i czas oczekiwania.

Próba graniczna — Próba kończy się dokładnie z dzwonkiem.

## B-8809 · Wymiana uszkodzonej sekcji · ReliefMapSwap

Przetwarzaj żądania wymiany według kolejności trasy. Wydaj pierwszy po ID zapas zgodny z wydaniem, współrzędnymi i kodem reliefu. Zwróć pary stary–nowy, niezrealizowane żądania i resztę zapasu. Uszkodzone sztuki izoluj.

Próba graniczna — Dwie szkoły potrzebują tego samego ostatniego zapasu.

## B-8810 · Potwierdzenie odbioru · ReliefMapProof

Dla manifestu wymaganych elementów odtwórz skany przyjęcia i cofnięcia. Zwróć przedziały kompletności, ostatni może być otwarty. Ponowny skan tego samego stanu nic nie zmienia, pomiń odcinki zerowe.

Próba graniczna — Cofnięcie legendy i ponowny odbiór w tej samej minucie.

## B-8811 · Kasety powrotne · ReliefMapReturn

Odtwórz położenie numerowanych kaset od bazy przez wydania do szkół i odbiory do auta aż po zwrot w bazie. Zwróć pierwszy niedozwolony ruch z indeksem albo wykaz kaset poza bazą według miejsca. Uwzględnij załadunek baza–auto.

Próba graniczna — Odbiór z innej szkoły niż miejsce wydania.

## B-8812 · Dodatkowy odbiór matrycy · ReliefMapDetour

Wstaw odbiór między dwa kolejne postoje ustalonej trasy z bazy do bazy. Użyj skierowanych czasów przejazdu, czasu obsługi i terminów zakończenia na wszystkich postojach. Bez oczekiwania. Zwróć najwcześniejszy możliwy powrót i indeks wstawienia, przy remisie mniejszy.

Próba graniczna — Najkrótszy wariant narusza termin późniejszej dostawy.

## B-8813 · Masa na kolejnych odcinkach · ReliefMapLoad

Z początkowej listy sztuk i zmian na przystankach wylicz masę po każdym rozładunku i następującym załadunku zwrotów. Podaj pierwszy moment przekroczenia limitu, także na starcie, i maksimum. Kontroluj obecność każdego ID.

Próba graniczna — Pełne auto zwalnia miejsce przed przyjęciem kaset.

## B-8814 · Opłacalność objazdu · ReliefMapMargin

Porównaj dwie oferty kursu z zapłatą, opłatami i zużyciem paliwa w ml na odcinkach. Zsumuj zużycie przed przeliczeniem po wspólnej cenie w groszach za litr, zaokrąglij połowę w górę raz na kurs. Pokaż obie marże i różnicę, oznacz remis.

Próba graniczna — Oba kursy przynoszą stratę, jeden ma niższy koszt paliwa.

## B-8815 · Nocne rozliczenie dostaw · ReliefMapLedger

Dla wybranego dnia i jednej firmy rozlicz opłacone udane kursy według chwili zapłaty. Z pełnej historii ustal klientów, którzy w tym dniu po raz pierwszy osiągnęli próg D102. Zwróć ich ID, chwilę odblokowania i dzienny przychód. Licz unikalne ID kursów, sprzeczne powtórzenia odrzuć.

Próba graniczna — Trzecia płatność o północy należy do nowego dnia, duplikat nie podwaja przychodu.
