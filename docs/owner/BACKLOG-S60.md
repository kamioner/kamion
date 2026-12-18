# S60 · Fala 65 · Miód z podlaskich pasiek

Propozycja codex-game-triage65-s25. Kolejność od odbioru do zwrotów opisuje kurs. Każdy model przyjmuje niezależne dane i sprawdza CargoFit.Check dla Pallets. Parametry próbne WORKING_VALUE. D102–106 bez zmian, D107 przewiduje testy offline oraz wspólny odbiór Unity.

## B-4101 · Odbiór z pasiek (HoneyCollection)

Dla każdej pasieki odejmij odebrane już wiadra od zgłoszonych. Zwróć pełne palety i resztę według jej normy pakowania. Zgłoś nadmiar odbiorów z ID pasieki.

## B-4102 · Rozdział po pożytkach (HoneyFlight)

Z partii wiader o znanej odmianie i roku zbioru utwórz osobne grupy. Zsumuj masę netto w gramach. Nie łącz tej samej odmiany z dwóch lat. Brak rocznika wskaż osobno.

## B-4103 · Kontrola ważenia (HoneyTare)

Od masy brutto palety odejmij tarę nośnika i wszystkich wiader. Porównaj netto z deklaracją, zwróć podpisaną różnicę w gramach i akceptację przy odchyleniu do tolerancji włącznie. Ujemne netto to błąd.

## B-4104 · Plomby przed wyjazdem (HoneySeal)

Porównaj manifest ID wiadra i numeru plomby z odczytami. Rozróżnij brak wiadra, obce wiadro i podmianę plomby. Powtórny identyczny skan ignoruj, sprzeczny zgłoś.

## B-4105 · Okno przyjęcia w rozlewni (HoneyDock)

Znajdź najwcześniejszą lukę na rozładunek od przyjazdu do zamknięcia rampy. Połącz nakładające się rezerwacje półotwarte. Czas obsługi to przygotowanie plus czas na paletę. Sprawdź dokładne dopasowanie.

## B-4106 · Zwolnienie partii po badaniu (HoneySample)

Dla każdej partii wybierz najnowszy wynik dostępny w chwili wyjazdu. Zwróć masę zwolnioną, wstrzymaną i oczekującą. Pomijaj przyszłe wyniki, odrzuć sprzeczne decyzje z tej samej minuty.

## B-4107 · Słoiki dla zamówienia (HoneyJarPlan)

Z masy dostępnej w gramach, zapasu pustych słoików i wieczek oraz zamówienia wylicz liczbę możliwych napełnień jednego formatu. Zwróć resztę miodu i wszystkie równoczesne ograniczenia.

## B-4108 · Etykiety partii (HoneyLabels)

Dopasuj rolki etykiet według odmiany, rocznika i gramatury do jednej partii słoików. Zużywaj najmniejsze napoczęte rolki przed pełnymi, potem pełne po ID. Zwróć pobrania i niedobór.

## B-4109 · Kartony sklepowe (HoneyCases)

Rozdziel słoiki według SKU na pełne kartony i luz według normy SKU. Przy wspólnym zapasie identycznych kartonów obsługuj SKU po ID. Pokaż ile pełnych kartonów czeka na opakowanie i ile sztuk pozostaje poza nimi.

## B-4110 · Wysokość palety (HoneyStack)

Dla jednolitych kartonów oblicz liczbę warstw mieszczących się pod limitem wysokości po odjęciu nośnika. Uwzględnij przekładki tylko między warstwami. Podaj pojemność w kartonach. Sprawdź styk i brak miejsca na pierwszą warstwę.

## B-4111 · Rezerwacja dla sklepów (HoneyAllocation)

Rozdziel pełne kartony jednego SKU między sklepy w kolejności terminów dostawy. Zamówienia bez zgody na podział pomijaj przy niedoborze. Zwróć przydziały, zaległości i pozostały zapas.

## B-4112 · Dostęp do palet przy drzwiach (HoneyDropOrder)

Dla jednego rzędu palet od drzwi i ustalonej listy przystanków wskaż pierwszy przystanek wymagający przestawienia towaru. Zwróć ID obcych palet przed ostatnią paletą tego sklepu po zdjęciu wcześniejszych dostaw. Sprawdź układ A B A.

## B-4113 · Protokół stłuczek (HoneyBreakage)

Z dostarczonych kartonów i zgłoszeń uszkodzonych pozycji słoików oblicz przyjęte sztuki i braki na karton. Wielokrotne zgłoszenie tej samej pozycji licz raz. Odrzuć numer poza zakresem od 1 do liczby sztuk.

## B-4114 · Wycofanie wskazanej partii (HoneyRecall)

Dla wybranego kodu partii odtwórz liczbę sztuk do odebrania w każdym sklepie z dostaw i dokonanych zwrotów. Nie kompensuj nadmiarowych zwrotów innym sklepem ani inną partią. Sprawdź dwa kody u jednego odbiorcy.

## B-4115 · Powrót wiader do pasiek (HoneyBucketReturn)

Dopasuj odzyskane wiadra po numerze do pasiek z rejestru wydań. Oddziel nieznane numery i brakujące zwroty, powtórny skan nie zwiększa stanu. Wskaż pasieki z pełnym kompletem wydanych wiader.
