# S83 · Fala 88 · Papier do podlaskich drukarni i książki do księgarń

Propozycja dla lidera. Etapy kursu można rozwijać równolegle. MODEL oznacza nazwę z karty. Integracja z grą wymaga osobnego zadania.

Model Game.Gameplay.MODEL ma być czystym C# z typami zagnieżdżonymi. Kurs paletowy wymaga CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown lub Incompatible zwróć werdykt bez wyniku operacji. Poza CargoFit używaj tylko biblioteki standardowej. Dane wejściowe przekazuje wywołujący. Bez zależności od innych kart i modyfikacji wejść. Odróżnij błędne dane od niewykonalności. Kontroluj ID, powielone definicje, zakresy i przepełnienia. Zachowaj kolejność zdarzeń. Pozostałe remisy rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i ciągłe minuty symulacji. Okna [od, do) pozwalają zakończyć obsługę na granicy. Parametry z danych, przykłady WORKING_VALUE.

D102 obowiązuje w całej fali. PLN, stała cena paliwa z danych, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedna firma na profil i raport o północy symulacji. Bez zapisu gry, UI, AI, świata, KTL, kierownic i migracji. D107 wymaga testów offline i przygotowania NUnit EditMode do zbiorczego odbioru.

## B-6401 · Zamówienie papieru · PaperOrder

Dla każdego formatu pomnóż nakład przez arkusze na egzemplarz, dodaj zapas z danych i odejmij dostępny stan. Zwróć minimalną liczbę pełnych ryz oraz nadwyżkę arkuszy. Sprawdź dokładną wielokrotność, brak jednego arkusza i nadmiar w innym formacie.

## B-6402 · Jednolity odcień nakładu · MillLots

Przydziel pełne ryzy z jednej partii o wymaganym odcieniu i formacie. Wybierz najmniejszą wystarczającą partię. Zwróć pozostały stan lub brak jednej odpowiedniej partii. Sprawdź remis i dwie zbyt małe partie wystarczające tylko łącznie.

## B-6403 · Masa papieru z banderolami · ReamMass

Oblicz masę palety z powierzchni arkusza w mm², gramatury w g/m², liczby arkuszy, opakowań i tary. Zaokrąglij w g w górę raz dla całej palety. Zwróć margines względem limitu. Sprawdź sumowanie ułamków i przekroczenie o gram.

## B-6404 · Układ ryz na palecie · ReamLayers

Porównaj dwie jednolite orientacje prostokątnych ryz w siatce bez wystawania. Uwzględnij zgodę na obrót, wysokość podstawy i limit piętrzenia. Zwróć pojemność, liczbę palet dla zamówienia i wypełnienie ostatniej. Sprawdź zakaz korzystnego obrotu oraz brak miejsca na warstwę.

## B-6405 · Awizacja w papierni · MillPickup

Dla gotowych od wskazanej minuty partii znajdź najwcześniejszy wspólny załadunek po przyjeździe w wolnym oknie jednej rampy. Czas to przygotowanie i obsługa każdej palety. Zwróć rampę, początek i postój. Sprawdź koniec na granicy i zakaz łączenia różnych ramp.

## B-6406 · Dostęp do palet od tyłu · PressDropOrder

Dla równoległych rzędów podanych od drzwi i ustalonej kolejności drukarni zdejmuj tylko dostępne palety bieżącego odbiorcy. Wskaż pierwszy zablokowany odbiór i ID przeszkód albo pełny plan. Sprawdź powtórzenie odbiorcy w rzędzie za obcą paletą i pustą linię.

## B-6407 · Kontrola opakowań po trasie · ReamWrap

Na podstawie kolejnych kontroli ryz odseparuj ryzy z rozdarciem lub zawilgoceniem. Późniejszy odczyt bez wady nie usuwa zgłoszenia. Zwróć ilości przyjęte i wstrzymane według partii oraz pierwszą przyczynę dla każdej ryzy. Sprawdź dwie wady jednej ryzy i obce ID.

## B-6408 · Czy prasa doczeka dostawy · PressBuffer

Symuluj stan arkuszy od podanej minuty. Na początku minuty dodaj dostawy, następnie pobierz pełną porcję dla prasy, przy niedoborze zachowaj resztę. Zwróć pierwszy przestój, liczbę minut postoju i stan końcowy. Sprawdź równoczesne dostawy i wznowienie po przerwie.

## B-6409 · Komplety składek do oprawy · BinderySets

Z zestawienia wymaganych składek i liczby odebranych dobrych sztuk wylicz maksymalną liczbę kompletnych książek, pozostałości według składki i braki do nakładu. Sprawdź brak całego rodzaju i recepturę z wieloma sztukami jednej składki.

## B-6410 · Pakowanie nakładu do kartonów · BookCartons

Dla jednego wydania i dostępnych typów pudeł znajdź jeden typ mieszczący nakład w najmniejszej liczbie kartonów przy limitach masy brutto i sztuk oraz stanie pudeł. Przy remisie minimalizuj łączną tarę. Zwróć też masę ostatniego kartonu. Sprawdź limit równy tarze i brak zapasu najlepszego typu.

## B-6411 · Podział nakładu między księgarnie · EditionSplit

Przydziel całe kartony proporcjonalnie do zamówień metodą największych reszt, do wysokości zamówień. Zwróć przydział, niezrealizowane ilości i wolny zapas. Sprawdź równe reszty, zerowy popyt i nadpodaż. Bez obliczeń zmiennoprzecinkowych.

## B-6412 · Którą księgarnię odwiedzić najpierw · BookshopRun

Porównaj obie kolejności dwóch odbiorców od drukarni do powrotu do bazy na podstawie kierunkowych czasów przejazdu, okien i czasu obsługi. Dopuszczaj czekanie. Wybierz najwcześniejszy wykonalny powrót i podaj plan minutowy. Sprawdź asymetrię tras i obie kolejności spóźnione.

## B-6413 · Pokwitowanie właściwego wydania · EditionProof

Porównaj skany kartonów z manifestem punktu i wydania. Rozróżnij przyjęte, brakujące, obce i powtórzone skany. Pierwszy skan obcego kartonu nie pokrywa braku. Sprawdź ten sam tytuł w innym wydaniu i podwójny skan poprawnego kartonu.

## B-6414 · Zwroty niesprzedanych egzemplarzy · BookReturns

Dla księgarni i wydania wylicz pulę zwrotu z pokwitowanych sztuk po odjęciu sprzedaży i uznanych zwrotów. Obsługuj kolejne zgłoszenia częściowo do limitu. Zwróć przyjęte i odrzucone ilości dla każdego zgłoszenia. Sprawdź wyczerpanie puli i sprzeczną historię.

## B-6415 · Rozliczenie kursu drukarni · PrintFreight

Wyceń kurs w groszach z podstawy za zakończony kurs, stawek za unikalne potwierdzone palety dostaw i odbiorów oraz kosztu paliwa w ml po cenie z danych w gr/l. Zaokrąglij koszt raz do najbliższego grosza, połówki w górę. Zwróć składniki i wynik bez księgowania. Sprawdź duplikat potwierdzenia, kurs otwarty bez rozliczenia i stratę.
