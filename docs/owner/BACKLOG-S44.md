# S44 · Kruszywo z kamieniołomu na budowę

Propozycja fali 49. Gracz wybiera źródło materiału, sprawdza załadunek, planuje dowóz i rozlicza kwity. Każdy model działa niezależnie na danych scenariusza. Wspólny punkt wejścia to istniejący CargoFit.Check z LooseBulk. Dane o masie i ograniczeniach są fikcyjne. Integracja z grą wymaga osobnego odbioru.

| Karta | Model | Pytanie gracza | Zakres | Próba brzegowa |
|---|---|---|---|---|
|B-2501|QuarrySource|Skąd odebrać kruszywo?|Spośród źródeł z właściwą frakcją i zapasem na cały kurs wybierz najmniejszą sumę metrów dojazdu i dowozu.|Najbliższe źródło ma za mało towaru.|
|B-2502|QuarryVolume|Ile zmieści skrzynia?|Z pojemności w litrach i gęstości w kg/m³ wylicz pełne kg w dół, ogranicz ładownością i wskaż wiążący limit lub remis.|Sprawdź ułamek kilograma i zerową gęstość.|
|B-2503|QuarryResidue|Czy skrzynia wymaga czyszczenia?|Rozróżnij pustą czystą skrzynię i pozostałość poprzedniej frakcji. Użyj kierunkowej tabeli dopuszczalnych następstw, brak wpisu oznacza brak decyzji.|Zezwolenie odwrotne nie wystarcza.|
|B-2504|QuarryLoader|Kiedy ładowarka będzie wolna?|Dla każdej ładowarki scal zajęte okresy i znajdź najwcześniejsze nieprzerwane okno od przyjazdu do zamknięcia zmiany. Zwróć ID i start.|Zajętości zagnieżdżone, koniec dokładnie na zamknięciu.|
|B-2505|QuarryBucket|Ile cykli ładowania?|Podziel żądane kg na pełne łyżki i ostatnią niepełną. Dolicz czas przygotowania raz i pełny czas cyklu także za niepełną łyżkę.|Dokładna wielokrotność bez pustego cyklu.|
|B-2506|QuarryScale|Ile faktycznie załadowano?|Powiąż tarę sprzed załadunku i późniejsze brutto po ID zestawu i kursu. Wyznacz netto oraz odchylenie od zamówienia w kg.|Odrzuć obcą tarę i brutto poniżej tary.|
|B-2507|QuarryTrim|Ile odsypać przed wyjazdem?|Oblicz najmniejszą liczbę całych porcji do usunięcia przy przekroczeniu limitu brutto. Pokaż pozostałą masę ładunku i niedobór względem zamówienia.|Ostatnia pełna porcja przekracza dostępny ładunek.|
|B-2508|QuarryDetour|Którędy przejedzie załadowany zestaw?|Znajdź najkrótszy wariant w metrach, na którym każdy odcinek dopuszcza podane brutto. Rozróżnij brak danych limitu i jawny brak ograniczenia.|Na krótszej trasie jeden most wyklucza przejazd.|
|B-2509|QuarryCover|Gdzie trzeba przykryć ładunek?|Przejdź po odcinkach z wymogiem przykrycia i zdarzeniach otwarcia lub zamknięcia na ich początku. Wskaż pierwszy naruszony odcinek i metry od startu.|Ponowne otwarcie po prawidłowym zamknięciu.|
|B-2510|QuarryBin|Na którą pryzmę zrzucić materiał?|Wybierz zgodną frakcję i najmniejszy wolny zapas miejsca po całym zrzucie w kg. Pusta pryzma przyjmuje dowolną frakcję.|Łączne miejsce wystarcza, lecz wymagałoby podziału.|
|B-2511|QuarryIntake|Ile miejsca zostanie przy dojeździe?|Symuluj stan zasobnika w kg do chwili dojazdu, uwzględniając stałe zużycie kg/min do zera oraz wcześniejsze dostawy. Grupuj równoczesne dostawy przed własną i zgłoś przepełnienie.|Przestój pustego zasobnika nie tworzy ujemnego stanu.|
|B-2512|QuarryShortage|Która budowa czeka najpilniej?|Dla każdej budowy wylicz zapas czasu do wyczerpania po odjęciu czasu dojazdu. Porównaj dokładne ułamki minut, wybierz najmniejszy, pomiń zerowe zużycie.|Dwie budowy z tym samym wynikiem po zaokrągleniu.|
|B-2513|QuarryTicket|Które kwity potwierdzają odbiór?|Po numerze kwitu połącz wydanie i odbiór dla jednego kursu. Suma potwierdzonych kg tylko dla zgodnych mas. Identyczny duplikat licz raz, konflikt wyklucz w całości.|Sprzeczny trzeci wpis po pozornym dopasowaniu.|
|B-2514|QuarryHaulage|Ile wyniesie przewoźne?|Dla potwierdzonych kg i stawki groszy za tonę oblicz kwotę kursu. Zaokrąglij do grosza raz, połówki w górę, potem zastosuj minimum za kurs. Brak masy do zapłaty daje zero.|Granica pół grosza i zerowy odbiór przy dodatnim minimum.|
|B-2515|QuarryRemainder|Czy zdążę domknąć zamówienie?|Z pozostałych kg, pojemności kursu w kg, czasu pierwszej dostawy i odstępu między kolejnymi policz liczbę kursów do terminu włącznie, ostatni ładunek i zaległe kg. Nie planuj nadwyżki.|Ostatni kurs dokładnie w terminie i wariant minutę później.|
