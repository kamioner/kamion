# S77 · Fala 82 · Ze szkółki leśnej do leśnictw na Podlasiu

Propozycja kursu ze szkółki do punktów sadzenia i z powrotem. Każda karta modeluje osobny etap na własnych danych. Podłączenie do gry pozostaje osobnym zadaniem.

Zaimplementuj czysty model Game.Gameplay.MODEL z typami zagnieżdżonymi. Dla tego kursu paletowego najpierw wywołaj CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown i Incompatible zwróć werdykt bez wyniku operacji. To jedyna zależność z gry. Nie korzystaj z innych kart.

Parametry z danych, przykłady WORKING_VALUE. Całkowite mm, g, grosze i minuty symulacji na ciągłej osi. Okna czasu [od, do), koniec obsługi dozwolony na granicy. Remisy po ID ordinal. Zachowaj kolejność zdarzeń i nie zmieniaj wejść. Sprawdź brak ID, powtórzone definicje, zakresy i przepełnienie. Odróżnij błędne dane od niewykonalności.

D102 obowiązuje bez zmian. PLN, stała cena paliwa z danych, oferty stałego klienta po 3 opłaconych dostawach, jedna firma na profil, raport o północy symulacji. Bez zapisu salda, UI, AI, świata, KTL, kierownic i migracji. D107 wymaga testów offline i przygotowania NUnit EditMode do zbiorczego odbioru.

| Karta | Model | Etap | Zachowanie i próba graniczna |
|---|---|---|---|
|B-5801|SeedlingOrder|Zamówienia leśnictw|Zsumuj zapotrzebowanie według leśnictwa, gatunku i pochodzenia. Rozdziel dostępne sadzonki według terminu sadzenia, potem ID zamówienia. Pokaż niedobory. Inne pochodzenie nie zastępuje zamówionego.|
|B-5802|SeedlingTrays|Obsada tac|Z podanych pustych miejsc na każdej tacy wylicz żywe sztuki i liczbę pełnych tac według partii. Powtórzenie pozycji lub indeks poza zakresem 1..N to błąd. Cała pusta taca jest poprawna.|
|B-5803|SeedlingLabels|Etykiety szkółki|Porównaj manifest tac z odczytami etykiet. Wypisz brakujące i obce ID, powtórne skany i niezgodne partie. Pierwszy błędny skan pozostaje widoczny po poprawnym.|
|B-5804|SeedlingShelves|Rozstaw półek|W kolejności od dołu umieść tace na osobnych półkach o regulacji co zadany krok. Zaokrąglaj wysokość roślin z luzem w górę, dolicz grubość każdej półki. Podaj pierwszą tacę poza limitem i niewykorzystaną wysokość. Dokładne dopasowanie przechodzi.|
|B-5805|SeedlingWetLoad|Masa po podlaniu|Do masy palet, stojaków i obsadzonych tac dodaj zatrzymaną wodę według pomiarów w gramach przed i po odpływie. Zwróć zapas lub nadmiar względem ładowności. Odpływ większy od dawki to błąd, równość z limitem jest dozwolona.|
|B-5806|SeedlingRackPick|Dobór stojaków|Wybierz najmniejszą liczbę dostępnych stojaków na zadaną liczbę jednakowych tac. Spośród remisów minimalizuj puste miejsca, potem porównaj posortowane listy ID. Każdy stojak tylko raz. Sprawdź przypadek, w którym największy stojak daje gorszy remis.|
|B-5807|SeedlingDoorOrder|Dostęp do palet|Dla rzędu palet od drzwi i kolejności przystanków wskaż pierwszy postój wymagający przełożenia oraz ID blokujących palet przed ostatnią odbieraną. Palety tego samego odbiorcy nie blokują się wzajemnie.|
|B-5808|SeedlingGateFit|Wjazd do szkółki|Porównaj wymiary załadowanego pojazdu z prześwitami bram, dodaj luz boczny po obu stronach i górny raz. Spośród dostępnych wybierz najkrótszy dojazd. Rozróżnij brak pomiaru od potwierdzonej ciasnoty i sprawdź równość.|
|B-5809|SeedlingCrewSlot|Spotkanie z brygadą|Znajdź najwcześniejszy ciągły rozładunek od przyjazdu we wspólnym czasie otwarcia składnicy i pracy jednej brygady. Scal stykające się zmiany tej samej ekipy. Nie łącz zmian różnych ekip. Podaj oczekiwanie i ID.|
|B-5810|SeedlingShade|Postoje bez osłony|Dla czasu przewozu oblicz najdłuższy ciągły okres bez osłony i łączny czas odsłonięcia jako dopełnienie sumy przedziałów osłony przyciętych do kursu. Wskaż przekroczenie limitu ciągłego. Dwa krótkie okresy rozdzielone osłoną nie sumują się do przekroczenia.|
|B-5811|SeedlingProbe|Kontrola wilgotności|Z próbek w promilach w kolejności czasu wyznacz minuty poniżej progu do odbioru. Odczyt obowiązuje do kolejnego pomiaru, najwyżej przez zadany czas. Osobno zwróć czas bez danych, również przed pierwszą próbką. Równość z progiem jest poprawna.|
|B-5812|SeedlingHandover|Odbiór częściowy|Rozlicz na każdej tacy sztuki przyjęte, odrzucone według przyczyny i pozostające w aucie z kolejnych wpisów. Odrzucone wracają osobno. Wskaż pierwszy wpis przekraczający stan bez częściowego księgowania tego wpisu.|
|B-5813|SeedlingReplant|Kurs uzupełniający|Z braków po odbiorze i pojemności tacy oblicz liczbę pełnych i rozpoczętych tac osobno dla każdego gatunku. Wyznacz minimalną liczbę kursów przy wspólnym limicie tac na auto. Dwie resztki różnych gatunków zajmują dwie tace.|
|B-5814|SeedlingReturn|Zwrot pustych stojaków|Śledź wydanie, przekazanie między leśnictwami i zwrot stojaka po ID. Zwróć aktualnego posiadacza i zaległe zwroty na wskazaną minutę. Zwrot w terminie jest poprawny, przekazanie przez obce leśnictwo zatrzymuje przetwarzanie.|
|B-5815|SeedlingFreight|Wycena przewozu|Policz ofertę w groszach z podstawy za kurs i opłaty za każdą rozpoczętą jednostkę postoju po odjęciu bezpłatnych minut osobno na każdym postoju. Zwróć składniki i sumę. Sprawdź koniec darmowego czasu i minutę ponad pełną jednostkę. Bez naliczania przychodu.|
