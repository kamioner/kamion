# S109 — Dostawy szkła na stojakach na Podlasiu

Propozycja fali 114. Fikcyjna trasa z zakładu pod Białymstokiem do odbiorców w Łomży. Gracz wybiera wyposażenie, planuje rozładunek i rozlicza zwroty. Modele reguł gry bez integracji. D102–D107. Kolejność tematyczna, brak zależności między kartami.

- B-9001 **Dobór stojaka** — Do pakietu dobierz dostępny stojak o najmniejszym zapasie nośności spośród pasujących wymiarami bez obrotu. Model `GlazingRackSelect`.
- B-9002 **Głębokość stosu** — Policz ile kolejnych tafli mieści się na stronie stojaka z przekładką tylko między taflami. Podaj wolną głębokość. Model `GlazingRackDepth`.
- B-9003 **Rozkład na strony** — Rozdziel uporządkowane pakiety jednym cięciem na lewą i prawą stronę. Minimalizuj różnicę mas przy limitach stron, w remisie wybierz wcześniejsze cięcie. Model `GlazingRackBalance`.
- B-9004 **Odbiór wózkiem** — Z tabeli malejącej nośności dla rosnących progów wysięgu wybierz pierwszy próg co najmniej równy wysięgowi. Porównaj z masą brutto stojaka. Model `GlazingRackFork`.
- B-9005 **Miejsce na platformie** — Znajdź pierwszą lukę na osi platformy na stojak z obustronnym odstępem w granicach platformy. Scal zajęte zakresy. Model `GlazingRackBay`.
- B-9006 **Kolejność rozładunku** — Dla stosu od zewnątrz wskaż minimalny prefiks do zdjęcia przy odbiorze wszystkich pakietów danego punktu i listę obcych do odłożenia w kolejności przywracania. Model `GlazingRackAccess`.
- B-9007 **Wjazd do hali** — Dla trasy z bramami podaj pierwszą zbyt wąską lub niską po doliczeniu luzu po bokach i nad ładunkiem. Podaj oba niedobory. Model `GlazingRackGate`.
- B-9008 **Rezerwacja suwnicy** — Znajdź najwcześniejszy ciągły termin zdjęcia wszystkich stojaków od przyjazdu w ramach zmiany z przerwami. Sumuj czasy obsługi. Model `GlazingRackCrane`.
- B-9009 **Postój pod gołym niebem** — Wyznacz łączny czas przecięcia odcinków deszczu z odcinkami braku osłony i chwilę wyczerpania dodatniego limitu. Model `GlazingRackExposure`.
- B-9010 **Kontrola po wstrząsie** — Dla próbek powyżej progu bezwzględnego przyspieszenia w mm/s² wskaż obecne wtedy stojaki do kontroli z pierwszym czasem alarmu. Model `GlazingRackShock`.
- B-9011 **Odbiór tafli** — Porównaj manifest i skany z oceną stanu po ID tafli. Oddziel przyjęte, uszkodzone, brakujące i obce. Powtórzenie identycznego skanu pomiń. Model `GlazingRackReceipt`.
- B-9012 **Dosyłka zamienników** — Przydziel wolne tafle do uszkodzonych według zgodności wymiarów bez obrotu, grubości i powłoki. Każdą zużyj raz, zwróć braki. Model `GlazingRackReplacement`.
- B-9013 **Powrót pustych stojaków** — Grupuj puste stojaki według typu do limitu sztuk w stosie. Oblicz długość powrotną z pełnej długości pierwszego i przyrostu kolejnych. Model `GlazingRackNest`.
- B-9014 **Kaucje za stojaki** — Rozlicz wydania i zwroty po numerze stojaka, zwracając pierwotną kaucję i saldo otwartych wydań po każdym zdarzeniu. Model `GlazingRackDeposit`.
- B-9015 **Dobowy koszt przetrzymania** — Po okresie bezpłatnym podziel najem według północy symulacji. Za każdą rozpoczętą płatną minutę nalicz stawkę i zastosuj osobny dzienny limit na stojak. Model `GlazingRackRent`.

