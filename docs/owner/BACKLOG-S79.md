# S79 · Fala 84 · Stoły bilardowe dla klubów na Podlasiu

Propozycja kursu paletowego. Gracz kompletuje stoły, planuje rozładunek i rozlicza zwroty. Wszystkie modele są niezależne. Każdy sprawdza CargoFit.Feature.Pallets na własnych danych scenariusza.

D102 zachowuje PLN, stałą cenę paliwa z danych, oferty stałego klienta po 3 opłaconych dostawach, jedną firmę na profil i raport o północy symulacji. Bez zapisu salda, zmian AI, świata, skórek, KTL, kierownic i migracji danych (D103–106). D107 wymaga prób offline, Unity dopiero przy odbiorze fali.

## Kompletacja

- B-6001 · BilliardSlateRun · Płyty z jednego kompletu · Grupuj płyty po komplecie. Porównaj indeksy z zakresem 1..N z zamówienia. Wypisz braki, duble i obce indeksy. Dubel blokuje wydanie mimo poprawnej liczby płyt.

- B-6002 · BilliardRailPairs · Bandy po obu stronach · Paruj lewe i prawe bandy według profilu i długości, po ID. Zwróć pary i resztę. Sprawdź równą liczbę stron przy niezgodnych profilach.

- B-6003 · BilliardClothCuts · Cięcie sukna · Z rolki odcinaj pełne pasy dla kolejnych stołów bez obrotu. Dodaj zapas z każdej strony. Podaj pozycje cięć i resztę do pierwszego braku. Sprawdź szerokość dokładnie z zapasem.

- B-6004 · BilliardPocketStock · Łuzy boczne i narożne · Z zapasów obu rodzajów i receptury na stół oblicz liczbę pakietów do limitu zamówienia, resztę i braki. Sprawdź równoczesny niedobór obu rodzajów.

- B-6005 · BilliardBallTray · Kasety z bilami · Porównaj skany przegródek z mapą oznaczeń. Wypisz puste miejsca, obce i źle włożone bile. Dwie zamienione bile to dwie pomyłki bez braków.

## Załadunek i trasa

- B-6006 · BilliardFrameNest · Ramy w skrzyni · Pierwsza rama zajmuje pełną wysokość, kolejne dodają zadany przyrost. Odejmij dno i pokrywę. Podaj ile ram z partii wejdzie i luz. Sprawdź brak milimetra do pierwszej ramy.

- B-6007 · BilliardSlatePallet · Masa palet płyt · Pakuj w kolejności do limitu brutto z tarą i przekładką między płytami. Podaj podział i masy. Zbyt ciężka sztuka unieważnia plan. Sprawdź zmianę palety przez samą przekładkę.

- B-6008 · BilliardLoadAccess · Dostęp od drzwi · Dla rzędu od drzwi i trasy klubów wypisz obce skrzynie wyjmowane przed ostatnią skrzynią odbiorcy. Przywracaj kolejność pozostałych po wizycie. Sprawdź tę samą przeszkodę na dwóch postojach.

- B-6009 · BilliardClubLift · Winda klubu · Sprawdź skrzynię względem otworu drzwi, kabiny i udźwigu. Dopuść obrót poziomy przed wjazdem. Zwróć orientacje i powody odmowy. Drzwi i kabina muszą pasować w tej samej orientacji.

- B-6010 · BilliardCrewSlot · Termin rozładunku · Scal stykające się okna osobno dla ekipy i rampy. Znajdź najwcześniejszy wspólny ciągły termin zadanej długości po przyjeździe lub zgłoś brak. Sprawdź koniec równy zamknięciu po północy.

## Odbiór i powrót

- B-6011 · BilliardRoomClearance · Miejsce na grę · Dla stołu pośrodku sali dodaj wymagany luz na kij z każdej strony. Oblicz brakujące mm na osiach w obu orientacjach. Sprawdź salę mieszczącą tylko sam stół.

- B-6012 · BilliardClubHandover · Odbiór częściowy · Porównaj wymagane skrzynie każdego stołu z dostarczonymi i uszkodzonymi. Oddziel braki od reklamacji, wydaj tylko komplet bez uszkodzeń. Powtórny skan nic nie zmienia.

- B-6013 · BilliardSwapLedger · Wymiana płyty · W kolejności reklamacji wydaj wolną płytę o najmniejszym ID zgodną z modelem, indeksem i grubością. Wypisz przydziały i braki. Przy jednej płycie druga reklamacja czeka.

- B-6014 · BilliardRackBackhaul · Powrót stojaków · Sumuj stojaki odbierane na trasie. Rozpoczęty stos zajmuje jedno miejsce, pojemność z danych. Podaj zajętość po postojach i pierwsze przekroczenie limitu. Sprawdź dopełnienie stosu w innym klubie.

- B-6015 · BilliardCaseDeposit · Kaucje za futerały · Z wydań w groszach i skanów zwrotu oblicz kwoty zwracane i zatrzymane według klubu. Wypisz obce ID i duble. Sprawdź zachowanie sumy przy różnych stawkach i powtórnym skanie.
