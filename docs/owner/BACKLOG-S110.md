# Fala 115 · S110 · Wynajem wyposażenia na imprezy na Podlasiu. Fikcyjne zlecenia. Każdy model działa samodzielnie na jawnych danych. Integracja osobno.

B-9101–9105 sprawdzają kompletację palet, B-9106–9110 planowanie obsługi, B-9111–9115 zwroty i rozliczenia. Wszystkie można realizować równolegle. D107.

## B-9101 · Komplety stołów (EventHireSets)

Oblicz liczbę pełnych zestawów z zapasów blatów i nóg według receptury oraz reszty obu części. Brak jednej nogi zmniejsza wynik o zestaw nawet przy nadmiarze blatów.

## B-9102 · Wybór sali (EventHireHall)

Spośród sal mieszczących wszystkie stoły i krzesła wybierz tę z najmniejszą niewykorzystaną powierzchnią po odjęciu strefy obsługi. Sumuj pola z danych. Równość dostępnego i wymaganego pola wystarcza.

## B-9103 · Skrzynie na krzesła (EventHireCases)

Dla każdego modelu policz minimalną liczbę skrzyń i wolne miejsca przy zakazie mieszania modeli. Pojemność zależy od modelu. Dwa różne modele po pół skrzyni wymagają dwóch skrzyń.

## B-9104 · Etykiety miejscowości (EventHireLabels)

Porównaj manifest palet z odczytami na rampie. Wypisz brakujące ID, obce ID i znane ID ze złą miejscowością. Powtórny identyczny skan pomiń, sprzeczny zgłoś jako błąd.

## B-9105 · Częściowy załadunek (EventHireBatch)

Z kolejki całych palet wybierz najdłuższy początkowy fragment mieszczący się w limicie masy i miejsc. Zwróć powód zatrzymania, także oba limity. Nie omijaj ciężkiej palety na rzecz lżejszej za nią.

## B-9106 · Wolna rampa (EventHireBay)

Dla każdej rampy scal zajęte przedziały i znajdź najwcześniejszy start całego rozładunku w godzinach pracy po przyjeździe. Zwróć najlepszą rampę. Rozładunek kończący się na początku rezerwacji pasuje.

## B-9107 · Brygada montażowa (EventHireCrew)

Na podstawie zmian policz pierwszy ciągły przedział wymaganej długości z co najmniej podaną liczbą osób. Scal zmiany tej samej osoby przed zliczeniem. Zmiana składu bez spadku liczebności zachowuje ciągłość.

## B-9108 · Kolejność dwóch dostaw (EventHireRoute)

Porównaj oba porządki wizyt z czasami przejazdów kierunkowych, oczekiwaniem i montażem w oknach. Wybierz wcześniejszy powrót do bazy, potem mniejsze oczekiwanie. Krótsza jazda przegrywa, jeśli drugi montaż kończy się po zamknięciu.

## B-9109 · Ostatni wyjazd (EventHireDeadline)

Dla ustalonej listy przystanków wylicz wstecz najpóźniejszy wyjazd z magazynu pozwalający zakończyć montaż przed otwarciem imprezy lub dokładnie wtedy. Uwzględnij okna ekip. Wcześniejszy koniec zmiany na pierwszym postoju wymusza wcześniejszy wyjazd.

## B-9110 · Zamiana partii (EventHireSwap)

Dla brakującej partii krzeseł wybierz pojedynczą partię z jawnej listy zamienników o najmniejszej nadwyżce po odjęciu rezerwacji. Zwróć nadwyżkę. Dwie za małe partie razem nie są kandydatem.

## B-9111 · Zwrot po imprezie (EventHireReturn)

Rozlicz wydane sztuki według umowy i modelu z zapisów zwrotów sprawnych i uszkodzonych. Zwróć saldo braków i odrębne uszkodzenia. Nadwyżka w jednej umowie jest błędem nawet przy niedoborze w drugiej.

## B-9112 · Rozliczenie kaucji (EventHireDeposit)

Zsumuj potrącenia za rozłączne braki i uszkodzenia według cennika modeli. Rozbij wynik na zatrzymaną kaucję, zwrot i dopłatę. Gdy koszt równa się kaucji, zwrot i dopłata wynoszą zero.

## B-9113 · Dopłata za opóźnienie (EventHireOvertime)

Po odjęciu czasu tolerancji nalicz stawkę za każdy rozpoczęty blok opóźnienia ostatniego zwrotu względem terminu. Zastosuj pułap umowy. Minuta ponad pełny blok uruchamia kolejny blok, także po północy.

## B-9114 · Kolejka napraw (EventHireRepair)

Przydziel uszkodzone stoły w kolejności zgłoszeń do najwcześniej wolnego stanowiska zgodnego z typem usterki. Zwróć czasy zakończenia i listę bez stanowiska. Brak zgodności dla pierwszego stołu nie blokuje kolejnego.

## B-9115 · Ponowny wynajem (EventHireReuse)

Dla modelu krzeseł oblicz najwcześniejszy termin zebrania żądanej liczby sztuk z zapasu i dostaw po czyszczeniu do wskazanego terminu. Odejmij stałą rezerwę magazynową. Dwie partie gotowe w tej samej minucie policz razem, również na granicy terminu.
