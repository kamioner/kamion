# S73 · Fala 78 · Transport piszczałek na Podlasiu

Propozycja dla gracza obsługującego warsztat renowacji organów. Gracz dobiera skrzynie, planuje odbiór z kilku miejsc i rozlicza zwroty według oznaczeń instrumentu. Wszystkie ograniczenia podaje fikcyjny scenariusz. Integracja z grą pozostaje osobnym zadaniem.

Każdy model korzysta wyłącznie z CargoFit i własnych danych. Karty można uruchomić równolegle. Kolejność poniżej opisuje przebieg kursu.

## B-5401 · Spis przed demontażem · PipeRankManifest

Porównaj oczekiwane pozycje (instrument, głos, numer) ze skanami. Zwróć braki, obce pozycje i powtórne skany osobno. Ten sam numer w dwóch głosach jest dozwolony.

## B-5402 · Dobór skrzyni · PipeCaseChoice

Dla jednej piszczałki odejmij od wymiarów wnętrza wkładki z obu stron każdej osi. Bez obrotu wybierz najmniejszą objętość zewnętrzną spośród pasujących skrzyń. Sprawdź styk i brak milimetra.

## B-5403 · Gniazda w skrzyni · PipeCradleSlots

Przydziel piszczałki od największej średnicy do najmniejszego wolnego gniazda o wystarczającej średnicy. Wyłącz uszkodzone gniazda. Zwróć mapę i listę nieprzydzielonych, także dla remisu średnic.

## B-5404 · Masa skrzyni · PipeCaseMass

Dodaj tarę, wkłady i masy sztuk raz na unikalną pozycję. Pokaż zapas do limitu brutto oraz pierwszą pozycję przekraczającą limit w kolejności pakowania. Sprawdź przeciążenie już po dodaniu wkładów.

## B-5405 · Zakręt korytarza · PipeStairTurn

Dla zadanej trasy ręcznego przenoszenia sprawdź każdy prosty odcinek według szerokości skrzyni i każdy kwadratowy podest według przekątnej podstawy przy obrocie wokół środka. Porównuj kwadraty bez zaokrąglania. Podaj pierwszą przeszkodę i sprawdź równość.

## B-5406 · Kursy windy · PipeLiftTrips

Podziel kolejkę skrzyń na kolejne kursy bez zmiany kolejności, wypełniając do limitu masy i miejsc. Odejmij masę obsługi w każdym kursie. Pojedyncza zbyt ciężka skrzynia blokuje plan. Sprawdź pustą kolejkę.

## B-5407 · Odbiór spod wieży · PipeDockWindows

Znajdź najwcześniejszy wspólny przedział dostępności ekipy i pojazdu po przyjeździe, wystarczający na nieprzerwany załadunek. Scal stykające się okna każdej strony. Zwróć czas oczekiwania lub brak terminu.

## B-5408 · Kolejność rozładunku · PipeBayOrder

Dla rzędów skrzyń opisanych od drzwi w głąb wyznacz obce skrzynie do tymczasowego wyjęcia przed wydaniem wszystkich sztuk wskazanego przystanku. Licz każdą przeszkodę raz. Sprawdź dwie sztuki za wspólną przeszkodą.

## B-5409 · Kontrola plomb · PipeSealChain

Przetwórz historię przekazań skrzyni. Wymagaj aktualnego posiadacza i zgodności plomby. Wymiana tylko w warsztacie z podaniem starego i nowego numeru. Zatrzymaj na pierwszej niezgodności i zwróć ostatni pewny stan.

## B-5410 · Odczyt rejestratora · PipeShockReview

Dla każdej skrzyni policz serie kolejnych próbek powyżej progu z danych. Przerwa dłuższa od zadanego odstępu kończy serię. Zwróć szczyt i pierwszy czas osiągnięcia wymaganej liczby próbek w serii. Brak danych oznacza brak oceny.

## B-5411 · Przyjęcie w warsztacie · PipeBenchQueue

Przydziel kolejne skrzynie według czasu przyjazdu do zgodnego stanowiska o najwcześniejszym możliwym starcie. Aktualizuj zajętość po każdej obsłudze. Pokaż oczekiwanie i nieobsłużone sztuki. Sprawdź równoczesne zwolnienie stanowisk.

## B-5412 · Komplet do odwiezienia · PipeReturnSets

Porównaj wymagane identyfikatory części każdego głosu z listą odebranych po naprawie oraz listą zatrzymanych do kontroli. Zatrzymanie ma pierwszeństwo. Wypisz gotowe głosy i powody blokady pozostałych. Odrzuć pustą definicję głosu.

## B-5413 · Pomyłki etykiet · PipeLabelSwap

Dla bijekcji skrzyń i etykiet docelowych rozłóż błędne przypisania na cykle. Pomiń poprawne, zaczynaj od najmniejszego ID i podaj minimalną liczbę zamian parami. Sprawdź cykl trzech i powtórzoną etykietę.

## B-5414 · Powrót pustych skrzyń · PipeEmptyStack

Dla jednego typu pustych skrzyń policz maksymalną liczbę w stosie z wysokości pierwszej i przyrostu każdej kolejnej, limitu sztuk i wysokości pojazdu. Podaj liczbę stosów oraz zajętych miejsc. Sprawdź zbyt niski pojazd i niepełny ostatni stos.

## B-5415 · Rozliczenie skrzyń · PipeHireLedger

Dla każdej wypożyczonej skrzyni licz rozpoczęte okresy po terminie do zwrotu lub chwili raportu. Stosuj stawkę i pułap z umowy osobno na sztukę. Pokaż sumę w groszach bez księgowania. Sprawdź termin, minutę po nim i zwrot po chwili raportu.

