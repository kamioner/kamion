# S95 · Fala 100 · Dostawy puzzli z podlaskiej wytwórni

Propozycja dla lidera. Wszystkie karty można wykonywać równolegle. Każda przyjmuje własne dane kursu paletowego. Integracja z grą pozostaje osobnym zadaniem.

Model Game.Gameplay.MODEL ma być czystym C# z typami zagnieżdżonymi. Kurs paletowy wymaga CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown lub Incompatible zwróć werdykt bez wyniku operacji. Poza CargoFit używaj tylko biblioteki standardowej. Dane wejściowe przekazuje wywołujący. Bez zależności od innych kart i modyfikacji wejść. Odróżnij błędne dane od niewykonalności. Kontroluj ID, powielone definicje, zakresy i przepełnienia. Zachowaj kolejność zdarzeń. Pozostałe remisy rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i ciągłe minuty symulacji. Okna [od, do) pozwalają zakończyć obsługę na granicy. Parametry z danych, przykłady WORKING_VALUE.

D102 obowiązuje w całej fali. PLN, stała cena paliwa z danych, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedna firma na profil i raport o północy symulacji. Bez zapisu gry, UI, AI, świata, KTL, kierownic i migracji. D107 wymaga testów offline i przygotowania NUnit EditMode do zbiorczego odbioru.

## B-7601 · Ile kompletów można wyciąć · PuzzleDepotSheets

Dla każdej grafiki podziel liczbę dobrych arkuszy każdego wzoru przez wymagane zużycie na pudełko. Zwróć minimum pełnych kompletów i wszystkie ograniczające wzory. Sprawdź remis i brak wzoru w magazynie.

## B-7602 · Czy dodruk pasuje do wykrojnika · PuzzleDepotRevision

Porównaj rewizję grafiki, wykrojnika i rozmiar arkusza z listą zatwierdzonych kombinacji dla zamówienia. Podaj odrzucone partie z powodami. Sprawdź zgodne wymiary przy obcej rewizji i zamianę osi bez zgody na obrót.

## B-7603 · Kontrola woreczków · PuzzleDepotBags

Dla każdego pudełka porównaj multizbiór kodów woreczków z recepturą edycji. Zwróć nadmiary i braki według pudełka. Sprawdź dwie zamiany znoszące się w sumie całej palety.

## B-7604 · Parowanie wieczek z podstawami · PuzzleDepotLids

Połącz wieczka i podstawy według edycji, języka i formatu, wewnątrz grup po rosnącym ID. Zwróć pary i pozostałości. Sprawdź nierówne liczebności oraz identyczną ilustrację w dwóch językach.

## B-7605 · Kartony mieszane dla sklepów · PuzzleDepotAssortment

Z zapasu pudełek zbuduj maksymalną liczbę identycznych kartonów o zadanej liczbie sztuk i różnych ilustracjach wewnątrz każdego. Zwróć skład i resztę. Sprawdź dominujący wzór oraz przypadek wymagający rozłożenia popularnych wzorów między kartony.

## B-7606 · Dobór obwolut promocyjnych · PuzzleDepotSleeves

Przydziel pojedyncze obwoluty pudełkom tej samej edycji według jawnej listy dozwolonych języków na obwolucie. Maksymalizuj liczbę par, zwróć także nieobsłużone ID. Sprawdź przypadek, w którym zachłanny wybór dwujęzycznej obwoluty blokuje drugą parę.

## B-7607 · Wysokość stosu pudełek · PuzzleDepotStack

Dla stosu od dołu znajdź najdłuższy prefiks mieszczący się w wysokości wraz z paletą i w limitach masy nad każdym pudełkiem. Wskaż pierwszą przeszkodę. Sprawdź równość z limitem i przeciążenie środkowego pudełka.

## B-7608 · Które premiery zdążą do sklepu · PuzzleDepotRelease

Dla gotowych palet wyznacz najwcześniejszy rozładunek po przyjeździe i po zniesieniu embarga w oknach sklepu. Oceniaj palety osobno. Sprawdź okno przez północ i embargo skracające okno poniżej czasu obsługi.

## B-7609 · Rozdział krótkiego nakładu · PuzzleDepotSplit

Rozdziel kartony jednej edycji proporcjonalnie do zamówień sklepów metodą największych reszt, do wysokości popytu. Zwróć przydział i wolny zapas. Sprawdź remis reszt, zerowy popyt i nadwyżkę podaży.

## B-7610 · Stojaki z egzemplarzami pokazowymi · PuzzleDepotDisplays

Na każdym przystanku zdejmij zwracane stojaki z sali i dołącz je do ładunku po wydaniu nowych z auta. Każdy nowy stojak wymaga osobnego egzemplarza pokazowego właściwej edycji z auta. Zwróć stan auta po każdym postoju i zatrzymaj się przed niewykonalnym postojem. Sprawdź brak egzemplarza i pełne auto zwalniające miejsce.

## B-7611 · Wstrzymanie partii po kontroli · PuzzleDepotRecall

Od wadliwych arkuszy przejdź przez relacje arkusz–pudełko–karton–paleta i wypisz objęte blokadą palety z przyczynami. Sprawdź dwie przyczyny na jednej palecie, nieznane odwołanie i czystą paletę tej samej edycji.

## B-7612 · Wysyłka brakujących elementów · PuzzleDepotSpare

Obsłuż zgłoszenia w kolejności wpływu z zapasu części według wykrojnika, rewizji i pozycji elementu. Realizuj zgłoszenie w całości albo pozostaw zapas. Sprawdź brak ostatniego elementu i późniejsze mniejsze zgłoszenie.

## B-7613 · Rozliczenie zwrotów z księgarni · PuzzleDepotReturns

Dla numerowanych pudełek powiąż zwrot z opłaconą pozycją dostawy do tego sklepu. Uznaj raz według historycznej ceny w groszach. Zwróć sumę i powody odmów. Sprawdź ponowny skan, obcy sklep i zmianę cennika.

## B-7614 · Obieg skrzyń z puzzlami demonstracyjnymi · PuzzleDepotCrates

Odtwórz historię przekazań skrzyń między autem, sklepami i magazynem. Odrzuć przekazanie od niewłaściwego posiadacza bez zmiany stanu. Podaj bieżącego posiadacza i czas od ostatniego poprawnego przekazania na moment kontroli. Sprawdź dwa zdarzenia w tej samej minucie i pustą historię.

## B-7615 · Raport dostaw kolekcji o północy · PuzzleDepotClose

Dla wskazanego dnia symulacji zsumuj według kolekcji kartony i grosze z opłaconych dostaw według chwili zapłaty. Powtórzenie identycznego potwierdzenia licz raz, sprzeczne dane tego samego ID odrzuć. Sprawdź obie granice doby i zapłatę dzień po dostawie.
