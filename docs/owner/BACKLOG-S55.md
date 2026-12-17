# S55 · Fala 60 · Dostawy bębnów kablowych na paletach

Propozycja scenariusza dla Podlasia. Dyspozytor dobiera kabel do tras ekip, sprawdza załadunek, a po dostawie odzyskuje opakowania i kaucje. Każdy model działa samodzielnie na danych scenariusza. Wartości próbne WORKING_VALUE. Brak zmian stawek i reguł D102, świata, UI, ruchu i sterowania. D107 obowiązuje.

Wspólna zależność tylko do odczytu w main 8dcffbf5ac to Game.Gameplay.CargoFit.Check z wymaganiem Pallets. Każdy model CableReel… ma osobną klasę testów B…Tests w EditMode. Wszystkie pozycje można zlecić równolegle.

## B-3601 · Dobór partii do odcinka (CableReelLotChoice)

Wybierz pojedynczy bęben właściwego typu z długością co najmniej równą zamówieniu. Minimalizuj nadwyżkę. Dwa krótsze bębny razem wystarczą, lecz odcinek musi być ciągły. Zwróć brak dopasowania.

## B-3602 · Cięcie na zamówienie (CableReelCutOrder)

Z jednego bębna realizuj odcinki w podanej kolejności. Każde oddzielenie pozostawiające resztę zużywa podany naddatek. Zatrzymaj się na pierwszym braku i podaj resztę oraz wykonane ID. Ostatni odcinek równy reszcie nie wymaga naddatku.

## B-3603 · Para do równoległych tras (CableReelPairMatch)

Znajdź dwa różne bębny tego samego typu i partii, oba wystarczające na zadaną trasę. Minimalizuj różnicę długości, następnie łączną nadwyżkę i parę posortowanych ID. Dwa idealne bębny z różnych partii nie tworzą pary.

## B-3604 · Masa po częściowym wydaniu (CableReelGrossLoad)

Dla każdej palety zsumuj tarę palety, bębna i iloczyn pozostałych metrów przez g/m. Zwróć łączną masę i pierwszy indeks przekroczenia udźwigu w kolejności załadunku. Pusty zwrot nadal obciąża pojazd obiema tarami. Równość z limitem dopuszczalna.

## B-3605 · Przejazd przez bramę magazynu (CableReelStandClearance)

Z wymiarów palety, średnicy i szerokości bębna oraz wysokości osi nad paletą wyznacz obrys zestawu. Uwzględnij grubość palety. Sprawdź obie orientacje względem szerokości i wysokości bramy, preferuj pierwotną. Oś początkowo w poprzek bramy. Obrót usuwa problem szerokości, ale nie wysokości. Odrzuć oś poniżej promienia. Dla nieparzystej średnicy zaokrąglij górę w górę do mm.

## B-3606 · Którą paletę trzeba przełożyć (CableReelBayAccess)

Dane to niezależne pasy od drzwi w głąb pojazdu i zbiór ID na bieżący postój. Zwróć w kolejności pasów i pozycji listę obcych palet do chwilowego zdjęcia przed najgłębszym celem w każdym pasie. Wspólna przeszkoda dla dwóch celów występuje raz. Nieznany cel to błąd.

## B-3607 · Wymiana pełnych bębnów na puste (CableReelReturnSwap)

Symuluj kolejne postoje przy limicie miejsc. Najpierw wydaj wskazane pełne palety, potem przyjmij wskazane zwroty. Zwróć pierwszy niemożliwy postój z powodem i stan sprzed niego. Kontroluj ID i rodzaj palety. Brak miejsca na ostatni zwrot cofa cały postój. Wydanie może zwolnić potrzebne miejsce.

## B-3608 · Kontrola znaczników metrażu (CableReelMeterAudit)

Dla kolejnych odczytów znacznika na kablu i deklarowanych wydań między nimi porównaj zmianę z wydaniem według zadanego kierunku numeracji. Podaj pierwszy błędny krok i odchylenie ze znakiem jako zmiana kierunkowa minus wydanie. Malejąca numeracja jest dopuszczalna. Zmiana wstecz zawsze zgłasza błąd nawet w granicy tolerancji.

## B-3609 · Plomba po otwarciu bębna (CableReelSealCustody)

Odtwórz historię jednego bębna od znanej plomby. Otwarcie wymaga zgodnego numeru, wydanie dodatnich metrów wymaga otwarcia i dostępnej ilości, zamknięcie wymaga nowego numeru. Podaj stan i indeks pierwszej odmowy. Ponowne użycie pierwszej plomby po kolejnej wymianie ma być odrzucone.

## B-3610 · Kaucje za opakowania zwrotne (CableReelDrumDeposit)

Rozlicz w groszach zdarzenia wydania z kwotą kaucji i zwrotu według ID bębna. Zwróć sumę aktywnych kaucji, wypłaty i odrzucone zdarzenia. Powtórzone aktywne wydanie i zwrot bez wydania pomijaj z powodem. Po zwrocie kolejne wydanie tego samego ID może mieć inną stawkę. Zwrot oddaje dokładnie ostatnią kaucję.

## B-3611 · Wspólny odbiór pustych bębnów (CableReelCollectionWindow)

Dla jednego magazynu znajdź najwcześniejszą minutę startu po przyjeździe, gdy przez cały podany czas obsługi dostępnych jest co najmniej K bębnów. Jedno okno na ID. Podaj K wybranych ID. Styk dwóch okien nie daje wspólnego czasu. Koniec obsługi dokładnie na zamknięciu dozwolony.

## B-3612 · Kolejka napraw opakowań (CableReelRepairQueue)

Jedno stanowisko obsługuje bez przerw w rozpoczętej pracy. Spośród dostępnych bębnów wybieraj najbliższy termin oddania, przy braku pracy przeskocz do przyjazdu. Podaj harmonogram i spóźnienia. Pilna naprawa przybyła w trakcie innej czeka. Przyjazd dokładnie na koniec bierze udział w wyborze.

## B-3613 · Przydział pustego bębna do nawinięcia (CableReelReuseGrade)

Zgodnie z tabelą dozwolonych par typ kabla i model bębna oraz limitów metrów wybierz wolny, sprawny egzemplarz o najmniejszej wystarczającej pojemności. Wskaż osobno brak wpisu dla typu i brak egzemplarza. Zablokowany egzemplarz o idealnej pojemności przegrywa z większym sprawnym.

## B-3614 · Rezerwa kabla na trasie (CableReelRouteReserve)

Dla kolejnych odcinków sumuj metry trasy oraz zapasy na obu końcach całej trasy i po jednym zapasie na każdy wewnętrzny węzeł. Podaj wymaganą długość i pierwszy odcinek z niedoborem na jednym bębnie. Zapas węzła obciążaj poprzedni odcinek. Pojedynczy odcinek uwzględnia oba końce i zero węzłów wewnętrznych.

## B-3615 · Inwentaryzacja bębnów po kursie (CableReelYardBalance)

Porównaj oczekiwane przypisanie ID do magazynów z listą skanów ID i magazynu. Zwróć rozłączne grupy brakujących, nadmiarowych, przemieszczonych i niejednoznacznych ID. Identyczne skany scalaj, wiele lokalizacji ma pierwszeństwo. Bęben w innym magazynie to jedno przemieszczenie. Sprzeczne skany obcego ID trafiają tylko do niejednoznacznych.
