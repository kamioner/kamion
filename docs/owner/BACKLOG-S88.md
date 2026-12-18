# S88 · G93 · Z podlaskich sadów do tłoczni i sklepów

Propozycja. Każdy etap działa osobno na danych wejściowych. MODEL zastępuje nazwa z nagłówka. Integracja z grą osobno.

Model Game.Gameplay.MODEL ma być czystym C# z typami zagnieżdżonymi. Kurs paletowy wymaga CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown lub Incompatible zwróć werdykt bez wyniku operacji. Poza CargoFit używaj tylko biblioteki standardowej. Dane wejściowe przekazuje wywołujący. Bez zależności od innych kart i modyfikacji wejść. Odróżnij błędne dane od niewykonalności. Kontroluj ID, powielone definicje, zakresy i przepełnienia. Zachowaj kolejność zdarzeń. Pozostałe remisy rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i ciągłe minuty symulacji. Okna [od, do) pozwalają zakończyć obsługę na granicy. Parametry z danych, przykłady WORKING_VALUE.

D102 obowiązuje w całej fali. PLN, stała cena paliwa z danych, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedna firma na profil i raport o północy symulacji. Bez zapisu gry, UI, AI, świata, KTL, kierownic i migracji. D107 wymaga testów offline i przygotowania NUnit EditMode do zbiorczego odbioru.

## B-6901 · Skrzynie dla sadu · OrchardPressBins

Oblicz liczbę skrzyń potrzebnych na zbiór i niedobór względem zapasu. Zwróć masę ostatniej skrzyni. Sprawdź zerowy zbiór, pełną skrzynię i gram ponad limit.

## B-6902 · Odbiór spod wiaty · OrchardPressPickup

Dla kolejki pełnych skrzyń zabierz najdłuższy prefiks mieszczący się w liczbie miejsc i udźwigu z tarą. Zwróć ID zabranych i pozostawionych. Nie omijaj zbyt ciężkiej pierwszej skrzyni.

## B-6903 · Wybór sadu po drodze · OrchardPressOrchards

Spośród ofert mieszczących się w wolnych miejscach i oknie odbioru wybierz największą masę netto, potem najmniejszy objazd w metrach. Uwzględnij czekanie i czas załadunku. Sprawdź remis i brak ofert.

## B-6904 · Ważenie przy tłoczni · OrchardPressScale

Od masy pojazdu przed rozładunkiem odejmij masę po nim i sumę tar zdjętych skrzyń. Porównaj netto z deklaracją, zwróć podpisaną różnicę oraz flagę przekroczenia tolerancji bezwzględnej. Sprawdź równość i ujemne netto.

## B-6905 · Kolejka do prasy · OrchardPressQueue

Przydziel dostawy według przyjazdu i ID do najwcześniej dostępnej prasy, przy równym możliwym starcie według ID prasy. Zwróć start, koniec i czekanie dla każdej dostawy. Sprawdź zajęte prasy i równoczesne przyjazdy.

## B-6906 · Odrzuty przy sortowaniu · OrchardPressSort

Zsumuj odrzuty według przyczyny i wyznacz masę przyjętą dla każdej partii. Odrzut ma unikalne ID i należy do jednej partii. Sprawdź obcą partię, całkowity odrzut i przekroczenie masy.

## B-6907 · Ile soku powstało · OrchardPressYield

Dla każdej odmiany zsumuj gramy przed przeliczeniem według wydajności w ml na kg. Zaokrąglaj w dół raz na odmianę. Zwróć ml według odmiany i razem. Sprawdź brak stawki i dwie porcje dające łącznie pełny ml.

## B-6908 · Rozlew do worków · OrchardPressFill

Rozlej zapas ml do pełnych worków jednej pojemności z limitem dostępnych worków i kartonów po jednym na worek. Zwróć liczbę opakowań i pozostałe ml. Sprawdź oba ograniczenia i resztę mniejszą niż worek.

## B-6909 · Partie na zamówienie · OrchardPressLots

Zarezerwuj kartony najpierw z najwcześniejszym terminem, wyłączając partie z terminem równym chwili dostawy lub wcześniejszym. Przy niedoborze zwróć brak bez częściowej rezerwacji. Sprawdź remis i podział między partie.

## B-6910 · Warstwy kartonów · OrchardPressLayers

Dla palety i jednolitych kartonów policz pojemność z limitu wysokości z paletą, kartonów na warstwę i masy brutto z tarą. Dopuść niepełną warstwę. Sprawdź brak miejsca i ograniczenie masą w połowie warstwy.

## B-6911 · Kolejność sklepów · OrchardPressStops

Porównaj obie kolejności dwóch sklepów od tłoczni do powrotu po kierunkowych czasach przejazdu. Uwzględnij okna, czekanie i obsługę. Wybierz najwcześniejszy powrót, potem mniejsze ID pierwszego sklepu. Sprawdź jedną oraz obie trasy niewykonalne.

## B-6912 · Uszkodzenia w drodze · OrchardPressClaims

Rozlicz skany uszkodzonych kartonów po ID względem manifestu sklepów. Powtórny skan tego samego kartonu pomiń, obcy zgłoś jako błąd. Zwróć liczbę dobrych i uszkodzonych dla każdego sklepu. Sprawdź sklep bez strat.

## B-6913 · Zwrot skrzyń do sadów · OrchardPressReturns

Odtwórz z wydań i zwrotów saldo skrzyń każdego sadu od podanego stanu początkowego. Wydanie zwiększa dług sadu. Zgłoś pierwszą operację schodzącą poniżej zera nawet gdy końcowe saldo byłoby dodatnie. Sprawdź pełny zwrot.

## B-6914 · Rozliczenie tłoczenia · OrchardPressInvoice

Dla każdego sadu nalicz opłatę za rozpoczęty kg przyjętej masy zsumowanej przed zaokrągleniem i za każdy napełniony worek. Odejmij zaliczkę, rozdziel dopłatę i zwrot. Sprawdź nadpłatę i dwie małe partie.

## B-6915 · Raport kursów z sokiem · OrchardPressMidnight

Z opłaconych kursów wybierz te z chwilą płatności w danej dobie symulacji. Zsumuj wpływy i koszt paliwa z łącznych ml po stałej cenie za litr, zaokrąglając raz do grosza, połówki w górę. Zwróć też wynik netto. Sprawdź obie północe, stratę i kurs nieopłacony.
