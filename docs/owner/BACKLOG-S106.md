# S106 · Fala 111 · Transport chłodniczy na Podlasiu

Fikcyjny kurs palet z produktami mlecznymi. Dyspozytor planuje załadunek, ocenia przebieg przewozu i rozlicza dostawę. Każdy model działa samodzielnie. D107 przewiduje testy offline i zbiorczy odbiór Unity po scaleniu.

Dane dostarcz wprost, bez importowania innych modeli fali. Koniec obsługi na granicy okna jest dopuszczalny. Czysty C# w Game.Gameplay, typy pomocnicze zagnieżdżone. Przed operacją dla przesyłek na paletach wywołaj CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared). Przy Unknown lub Incompatible zwróć werdykt bez wyniku. Nie zmieniaj wejścia. Rozróżnij błędne dane i niewykonalność. Sprawdź identyfikatory, odwołania, zakresy i przepełnienia. Zachowaj kolejność zdarzeń, pozostałe remisy rozstrzygaj po ID ordinal. Czas w ciągłych minutach symulacji, przedziały [od, do), masa w g, długość w mm, kwoty w groszach. Parametry z danych fikcyjnego scenariusza, przykłady WORKING_VALUE.

D102 obejmuje PLN, stałą cenę paliwa z ustawień, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedną firmę na profil i raport o północy symulacji. Bez zapisu gry, UI, skórek, ruchu AI, scen, świata, KTL, kierownic i migracji. Integracja osobno.

## B-8701 · Kompletacja partii · DairyHaulPick

Wybierz kartony wskazanego produktu według najkrótszego pozostałego terminu, pomijając partie wygasłe w chwili odbioru. Zwróć pobrania i niedobór. Próba graniczna — Partia wygasa dokładnie przy odbiorze i pozostaje w magazynie.

## B-8702 · Warstwy skrzynek · DairyHaulLayer

Policz pojemność palety przy jednolitym ułożeniu prostokątnych skrzynek w obu orientacjach. Uwzględnij wysokość podstawy, tarę i limit masy brutto. Zwróć lepszą orientację, przy remisie bez obrotu. Próba graniczna — Ostatnia skrzynka osiąga dokładnie limit masy i mieści się.

## B-8703 · Wspólna nastawa · DairyHaulZone

Wyznacz przecięcie zamkniętych zakresów temperatur partii i agregatu w dziesiątych częściach stopnia C. Wybierz nastawę najbliższą bieżącej lub zgłoś konflikt. Próba graniczna — Zakresy stykają się w jednym punkcie i ta nastawa jest dozwolona.

## B-8704 · Schłodzenie przed załadunkiem · DairyHaulPrecool

Z danych o aktualnej i docelowej temperaturze oraz spadku na minutę wyznacz pierwszą pełną minutę gotowości. Porównaj z terminem podstawienia. Próba graniczna — Niepełna minuta wymaga zaokrąglenia w górę i powoduje spóźnienie.

## B-8705 · Okno załadunku · DairyHaulDock

Znajdź najwcześniejszy wolny przedział obsługi w godzinach pracy rampy po przyjeździe pojazdu. Scal nakładające się blokady. Próba graniczna — Obsługa kończy się dokładnie na początku blokady i jest możliwa.

## B-8706 · Plomba drzwi · DairyHaulSeal

Odtwórz stan z kolejnych założeń i zdjęć plomb. Wymagaj zgodności numeru przy zdjęciu i zakazuj ponownego użycia. Zwróć pierwsze naruszenie lub aktywny numer. Próba graniczna — Ponowne założenie zdjętej plomby zgłasza naruszenie.

## B-8707 · Zasięg agregatu · DairyHaulRange

Od zapasu energii w Wh odejmuj zużycie odcinków według minut i Wh na minutę. Wskaż pierwszy odcinek naruszający rezerwę lub zapas po trasie. Próba graniczna — Stan równy rezerwie pozwala dojechać.

## B-8708 · Czas otwarcia drzwi · DairyHaulDoor

Przytnij otwarcia różnych drzwi do czasu kursu, policz długość sumy przedziałów oraz najdłuższe ciągłe otwarcie dowolnych drzwi. Próba graniczna — Stykające się otwarcia tworzą jeden okres bez przerwy.

## B-8709 · Przerwy w rejestracji · DairyHaulProbe

Z uporządkowanych chwil pomiarów i granic kursu wypisz odstępy dłuższe od dopuszczalnego oraz największą przerwę. Odrzuć cofnięcie czasu. Próba graniczna — Bez pomiarów cały kurs jest jednym odstępem.

## B-8710 · Odchylenia temperatury · DairyHaulExposure

Dla kolejnych przyległych okresów stałej temperatury zsumuj minuty poza domkniętą normą i wskaż pierwszy moment przekroczenia łącznego limitu pełnych minut. Próba graniczna — Powrót do normy nie zeruje wcześniejszego zużycia limitu.

## B-8711 · Termin przy dostawie · DairyHaulShelf

Dla każdej partii porównaj termin przydatności z końcem rozładunku i minimalnym wymaganym dalszym okresem ważności. Rozdziel partie przyjęte, wygasłe i zbyt krótkie. Próba graniczna — Dodatni pozostały okres równy minimum wystarcza.

## B-8712 · Przeładunek awaryjny · DairyHaulTransfer

Z wolnych pojazdów chłodniczych o wystarczającej ładowności wybierz ten, który najwcześniej zakończy przeładunek przed upływem dopuszczalnego postoju lub na jego granicy. Uwzględnij dojazd i czas obsługi. Próba graniczna — Szybszy pojazd z niedoborem ładowności odpada.

## B-8713 · Różnice przy odbiorze · DairyHaulReceipt

Porównaj manifest kartonów z wieloma skanami ilości dla każdej partii. Zwróć osobno niedobory, nadwyżki i obce partie. Odrzuć powtórzone ID skanu. Próba graniczna — Obca partia nie kompensuje braku tej samej liczby kartonów.

## B-8714 · Zwrot pojemników · DairyHaulCrates

Na podstawie salda początkowego i kolejnych wydań oraz zwrotów prowadź saldo według odbiorcy i rodzaju skrzynki. Wskaż pierwszą próbę zwrotu ponad stan. Próba graniczna — Nadwyżka u innego odbiorcy nie pokrywa zwrotu.

## B-8715 · Koszt chłodzenia na dobę · DairyHaulMidnight

Rozdziel niepokrywające się okresy pracy agregatu ze stawkami w groszach za minutę na doby symulacji. Zwróć minuty i koszt każdej doby oraz sumę kontrolną. Próba graniczna — Okres kończący się o północy nie tworzy wpisu następnego dnia.
