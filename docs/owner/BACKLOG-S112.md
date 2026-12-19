# S112 · Fala 117 · Dostawy na regaty wioślarskie na Podlasiu

Propozycja dla gracza przewożącego wyposażenie na zawody i odbierającego je po ostatnim biegu. Wszystkie modele niezależne. Jedyna zależność projektowa to Gameplay/CargoFit.cs. D107 wymaga prób offline oraz testów NUnit EditMode do późniejszego odbioru w Unity.

Czysty C# w Game.Gameplay, typy pomocnicze zagnieżdżone. Przed operacją dla sprzętu na paletach wywołaj CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown lub Incompatible zwróć werdykt bez wyniku. Nie zmieniaj wejścia. Rozróżnij błędne dane i niewykonalność. Sprawdź identyfikatory, odwołania, zakresy i przepełnienia. Zachowaj kolejność zdarzeń, pozostałe remisy rozstrzygaj po ID ordinal. Czas w ciągłych minutach symulacji, przedziały [od, do), masa w g, długość w mm, kwoty w groszach. Parametry z danych fikcyjnego scenariusza, przykłady WORKING_VALUE.

D102 obejmuje PLN, stałą cenę paliwa z ustawień, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedną firmę na profil i raport o północy symulacji. Bez zapisu gry, UI, skórek, ruchu AI, scen, świata, KTL, kierownic i migracji. Integracja osobno.

## B-9301 · Zestawy na tory · RegattaLaneKit

Z receptury toru i zapasów boi, linek i kotew oblicz liczbę całych torów do limitu zamówienia oraz braki do pełnej obsady.

Próba graniczna — Zapas jednej części wystarcza dokładnie na ostatni tor.

## B-9302 · Skrzynie boi · RegattaBuoyCrate

Rozdziel boje według koloru do osobnych skrzyń. Pojemność ogranicza liczba gniazd i masa brutto z tarą. Zwróć minimalną liczbę skrzyń i masy.

Próba graniczna — Jedna boja z tarą przekracza limit.

## B-9303 · Tablice numerowe · RegattaLaneLabel

Porównaj listę aktywnych torów z numerami tablic startowych i metowych. Wskaż brakujące pary, nadmiarowe sztuki i nieaktywne numery z podziałem na koniec toru.

Próba graniczna — Dwie tablice startowe nie zastępują metowej.

## B-9304 · Stosy segmentów pomostu · RegattaPontoonStack

Pakuj segmenty w podanej kolejności w maksymalne kolejne stosy jednego typu. Uwzględnij wysokość palety i przekładki tylko między segmentami. Zwróć granice stosów i wysokości.

Próba graniczna — Ostatnia przekładka między elementami daje dokładny limit.

## B-9305 · Stelaże na wiosła · RegattaOarRack

Przypisz każdemu wiosłu jedno wolne gniazdo o wystarczającej długości. Rozpatruj najdłuższe najpierw, wybieraj najkrótsze pasujące gniazdo. Wypisz nieprzydzielone sztuki.

Próba graniczna — Dwa identyczne wiosła konkurują o jedno gniazdo.

## B-9306 · Wydawanie pakietów klubom · RegattaCrewIssue

Dla kolejki klubów wydawaj komplet zamówionych rozmiarów kamizelek albo pomijaj cały klub. Zwróć wydania, odmowy i stan magazynu.

Próba graniczna — Po odmowie kolejny klub otrzymuje cały dostępny zapas.

## B-9307 · Obieg radiotelefonów · RegattaJudgeRelay

Dla okien pracy sędziów z czasem zwrotu doliczonym po każdej zmianie wyznacz minimalną pulę urządzeń i pierwszy moment szczytu.

Próba graniczna — Koniec zwrotu pokrywa się z początkiem kolejnej zmiany.

## B-9308 · Zestawy pomiaru czasu · RegattaTimingPair

Łącz nadajniki i odbiorniki według identycznego kodu kanału, po ID w każdej grupie. Zwróć pary i listy wolnych urządzeń.

Próba graniczna — Kanały o kodach 01 i 1 są różne.

## B-9309 · Dojazd do pomostu · RegattaDockGap

Znajdź najwcześniejszy ciągły rozładunek od przyjazdu do zamknięcia nabrzeża poza blokadami biegów. Połącz nakładające się blokady i podaj czas oczekiwania.

Próba graniczna — Rozładunek kończy się w chwili pierwszej blokady.

## B-9310 · Dowóz przed biegami · RegattaHeatDrop

W ustalonej kolejności przystanków sumuj przejazdy i rozładunki. Dla każdej paczki odejmij czas montażu od startu jej biegu. Podaj zapas minut względem zakończenia rozładunku i pierwsze spóźnienie.

Próba graniczna — Dwie paczki z jednego postoju mają różne terminy.

## B-9311 · Wycofanie partii chorągiewek · RegattaFlagRecall

Na podstawie wydań i zwrotów według partii i stanowiska odtwórz miejsca odbioru wskazanej partii. Odrzuć zwrot ponad aktualne wydanie.

Próba graniczna — Zwrot poprzedza wydanie mimo zerowego salda końcowego.

## B-9312 · Masa sprzętu po zawodach · RegattaWetReturn

Do masy suchej każdej sztuki dodaj zmierzony przyrost z danych odbioru. Sumuj masę kolejnych palet z tarą i wskaż pierwszy postój ponad ładowność oraz nadwyżkę.

Próba graniczna — Suchy ładunek się mieści, po doliczeniu przyrostu przekracza limit.

## B-9313 · Powrót do klubów · RegattaClubBackhaul

Z sekwencji palet od drzwi i kolejności klubów wyznacz przy każdym postoju liczbę obcych palet do chwilowego zdjęcia przed ostatnią własną. Po odbiorze zachowaj porządek pozostałych.

Próba graniczna — Dwie palety klubu rozdziela jedna obca.

## B-9314 · Kaucje za skrzynie · RegattaCrateBond

Dla manifestu skrzyń z kaucjami przypisanymi przy wydaniu rozdziel kwoty na zwrócone, sporne po uszkodzeniu i nadal otwarte. Odrzuć drugi zwrot tego samego ID.

Próba graniczna — Zmiana bieżącej stawki nie zmienia kwoty zwrotu.

## B-9315 · Rozliczenie postoju technicznego · RegattaPierWait

Przytnij potwierdzone blokady do pobytu ciężarówki, policz ich sumę bez dublowania minut. Odejmij jednorazowy czas wolny i nalicz stawkę za każdą rozpoczętą jednostkę do limitu kwoty.

Próba graniczna — Jedna minuta ponad czas wolny uruchamia pierwszą jednostkę.
