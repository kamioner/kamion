# S70 · Fala 75 · Turniej szermierczy

Podlaski scenariusz dostawy wyposażenia turnieju szermierczego. Zaimplementuj samodzielny model C# w Game.Gameplay, publiczna klasa statyczna z typami zagnieżdżonymi. Dla kursu paletowego wywołaj CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown lub Incompatible przekaż status bez wyniku. Jedyna zależność gry to istniejący Gameplay/CargoFit.cs. Integracja z ekranem i zapisem poza falą.

Przykłady to WORKING_VALUE. Parametry z danych, całkowite mm, g, minuty symulacji na ciągłej osi, metry tras i grosze. Przedziały [od, do), równość limitu dozwolona. Zachowaj kolejność operacji, pozostałe remisy rozstrzygaj po ID ordinal. Nie modyfikuj wejścia. Rozróżnij błędne dane i brak rozwiązania. Sprawdź zakresy, przepełnienia i unikalność ID definicji.

D102 bez zmian. PLN, stała cena paliwa z danych, klient po 3 opłaconych dostawach, jedna firma na profil, raport o północy symulacji. Bez księgowania, UI, AI, KTL, kierownic, generacji świata i migracji.

## B-5101 · FencingPanels · Nawierzchnia podestu

Podziel prostokąt podestu na siatkę pełnych paneli bez cięcia. Porównaj obie jednolite orientacje, preferuj podstawową. Zwróć wiersze, kolumny i niedobór sztuk względem magazynu.

Odbiór — Podest 6×4 i panel 2×3 dają 4 sztuki po obrocie. Przy stanie 3 brak jednej. Dla 5×4 brak układu.

## B-5102 · FencingBoards · Barierki i furtki

Odejmij szerokości otworów od każdego boku osobno. Sprawdź położenie i rozłączność otworów. Każdy pozostały odcinek musi być wielokrotnością długości barierki. Wskaż pierwszy wadliwy odcinek.

Odbiór — Bok 10, furtka [4,6), banda 2 daje 4 sztuki. Przesunięcie furtki o 1 uniemożliwia montaż mimo tej samej sumy.

## B-5103 · FencingCorners · Komplety narożne

Każdy narożnik wymaga lewej i prawej połówki tej samej serii. Policz komplety według serii, nadwyżki obu stron i brak do zamówienia.

Odbiór — Serie o stanach L/P 3/1 i 1/3 dają 2 komplety. Do 4 brakuje 2.

## B-5104 · FencingCovers · Maty ochronne

Pasy biegną wzdłuż całej podestu. Policz minimalną liczbę pasów na szerokość z zakładką między sąsiadami. Z jednakowych rolek tnij wyłącznie pełne pasy. Zwróć liczbę rolek i resztę każdej.

Odbiór — Szerokość 9, pas 5, zakładka 1 dają 2 pasy. Długość 6 i rolka 11 wymagają 2 rolek, po 5 reszty. Zakładkę 5 odrzuć.

## B-5105 · FencingCrates · Skrzynie na rękawice

Pakuj pary według rozmiaru bez mieszania rozmiarów. Dla wspólnej pojemności oblicz liczbę skrzyń, puste miejsca i niedobór skrzyń względem zapasu.

Odbiór — Przy limitach po 6 par zamówienia 7 i 5 wymagają 3 skrzyń z 6 wolnymi miejscami. Stan 2 oznacza brak jednej.

## B-5106 · FencingStacks · Ochrona dolnego panelu

Sprawdź stos od góry do dołu. Każda warstwa ma masę i limit masy nad nią. Zwróć ID pierwszej przeciążonej warstwy oraz nadmiar.

Odbiór — Masy 3, 5, 2 i limity 0, 3, 7 przeciążają dół o 1. Limit 8 wystarcza.

## B-5107 · FencingForks · Dostęp wideł do palety

Dla dwóch kieszeni i zadanej szerokości wideł sprawdź oferowane pary pozycji lewych krawędzi wideł. Wymagaj pełnego wsunięcia obu w odpowiednie kieszenie. Wybierz najmniejszy poprawny rozstaw, potem ID.

Odbiór — Kieszenie [0,4) i [10,14), szerokość 3. Pozycje 1 i 10 pasują z rozstawem 9, pozycje 2 i 10 odpadają.

## B-5108 · FencingCanopy · Wjazd pod zadaszenie

Z wysokości platformy, najwyższej palety i zapasu z danych wyznacz wymaganą skrajnię. Wskaż pierwszą za niską belkę na trasie i brakujące mm. Nieznany prześwit zatrzymuje ocenę.

Odbiór — Suma 1000+1200+100 przechodzi pod 2300, przy 2290 brak 10. Nieznana pierwsza belka nie daje zgody.

## B-5109 · FencingBays · Miejsce na rozpakowanie

Wyznacz pierwszy wolny ciąg sąsiednich pól o wymaganej długości w jednym rzędzie placu. Przeszukuj rzędy w kolejności danych. Nie łącz końca rzędu z początkiem następnego.

Odbiór — Dla układu zajęte/wolne i wolne/wolne wskaż drugi rząd dla 2 pól. Dla 3 brak miejsca.

## B-5110 · FencingCrew · Okno wspólnej pracy

Znajdź najwcześniejszy ciągły czas na rozładunek od przyjazdu przy jednoczesnej dostępności operatora i ekipy. Scal stykające się dyżury tej samej strony. Zwróć start i postój.

Odbiór — Przyjazd 8, operator [5,10) i [10,15), ekipa [9,13). Praca 4 zaczyna się o 9 po 1 min oczekiwania. Dla 5 brak okna.

## B-5111 · FencingSequence · Kolejność montażu

Dla stosu od drzwi i wymaganej permutacji wyładunku odkładaj blokujące palety na plac. Pobieraj żądaną paletę z placu bez przekładania pozostałych. Wyznacz szczyt zajętości i pierwszą paletę ponad limit.

Odbiór — Stos A B C, żądanie C A B wymaga 2 miejsc. Przy jednym blokuje B. Obce ID odrzuć.

## B-5112 · FencingLighting · Zestawy oświetlenia

Dla każdej strefy policz pełne zestawy ze słupka, oprawy i dwóch uchwytów. Rozdziel wspólne komponenty według kolejności potrzeb stref. Zwróć braki zestawów i pozostałe komponenty.

Odbiór — Stany 4, 3, 5 oraz potrzeby 1 i 2 dają przydział 1 i 1. Pozostają 2 słupki, oprawa i uchwyt.

## B-5113 · FencingInspection · Kontrola po rozładunku

Przetwórz historię oględzin paneli według ID. Ostatni wynik zastępuje wcześniejszy. Podaj osobno dopuszczone, uszkodzone i niesprawdzone panele manifestu. Obce ID zgłoś jako błąd.

Odbiór — Manifest A B C, A uszkodzony potem sprawny, B uszkodzony. Do użycia tylko A, do wymiany B, C czeka.

## B-5114 · FencingRescue · Dowóz brakujących części

Wybierz pojedynczy magazyn pokrywający cały koszyk braków według kodów. Dodaj czas kompletacji i dojazdu do chwili zgłoszenia. Odrzuć spóźnione oferty, wybierz najkrótszy dystans, potem ID.

Odbiór — Termin 60 od chwili 0. Bliższy magazyn z czasem 61 przegrywa z pełnym na 60. Dwa częściowe nie tworzą oferty.

## B-5115 · FencingReturns · Zwrot stojaków po demontażu

Porównaj wydane stojaki z odczytami zwrotów. Każdy numer rozlicz raz. Wskaż brakujące, obce i powtórzone numery osobno. Oblicz zwrotną kaucję tylko za unikalne własne sztuki według ich stawek z danych.

Odbiór — Wydano A za 300 gr i B za 500 gr. Skan A A X daje 300 gr, brak B, obcy X i duplikat A.
