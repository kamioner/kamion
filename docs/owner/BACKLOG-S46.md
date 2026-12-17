# BACKLOG-S46 · Z podlaskiego gospodarstwa do młyna

Propozycja fali 51. Niezależne modele decyzji podczas jednego przewozu zboża luzem. D102–D107. Dane wejściowe dostarcza wywołujący. Progi jakości pochodzą z umowy w grze. Podłączenie do zleceń i interfejsu pozostaje osobnym etapem.

| Karta | Decyzja | Zakres | Model |
|---|---|---|---|
| B-2701 | Rezerwacja ziarna w gospodarstwie | Od zapasu odejmij aktywne rezerwacje innych kierowców. Zwróć dostępną masę i brak do zamówienia. Rezerwacja wygasa w chwili odbioru. | GrainBooking |
| B-2702 | Czy próbka obejmuje ten kurs? | Znajdź ostatni wynik badania danej partii dostępny przed lub w chwili załadunku. Odróżnij brak, przekroczenie maksymalnego wieku i ważny wynik. | GrainSample |
| B-2703 | Klasa odbioru w młynie | Wybierz pierwszą klasę z listy priorytetowej spełniającą maksimum wilgotności i zanieczyszczeń oraz minimum białka. Podaj powody odrzucenia wyższych klas. | GrainGrade |
| B-2704 | Ile wilgotnej partii można dobrać? | Dla suchej bazy i wilgotniejszego dodatku znajdź największą całkowitą masę dodatku z zapasu przy limicie średniej ważonej wilgotności i ładowności. Bez zaokrąglania średniej. | GrainBlend |
| B-2705 | Dopuszczenie skrzyni po poprzednim ładunku | Z macierzy przejść między produktami odczytaj zakaz, zgodę lub wymóg mycia. Weryfikuj zakończenie mycia po rozładunku i przed nowym załadunkiem, dopuszczając równość. | GrainWash |
| B-2706 | Podział między komory | Rozdziel zamówienie w kolejności komór do wolnych limitów masy. Pomiń zaplombowane i zawierające obcą odmianę. Podaj resztę. | GrainHatches |
| B-2707 | Kiedy skończy się załadunek? | Oblicz najwcześniejsze zakończenie podawania ziarna przy stałej wydajności kg/min i przerwach. Połącz nakładające się postoje. Podaj niedobór do końca zmiany. | GrainAuger |
| B-2708 | Czy zestaw mieści się na wadze? | Wybierz najbliższą otwartą wagę o wystarczającej długości pomostu w mm i nośności brutto. Użyj podanych odległości drogowych w m. | GrainScale |
| B-2709 | Powiązanie dwóch ważeń | Skojarz ważenie brutto przed wysypem z pierwszą późniejszą tarą tego zestawu i kursu w tym samym punkcie. Zwróć netto i identyfikatory kwitów. | GrainTicket |
| B-2710 | Kontrola plomb przed wysypem | Porównaj numery plomb według komory z listem przewozowym. Wykaż brakujące, obce i zamienione. Odrzuć powtórzone numery. | GrainSeal |
| B-2711 | Wybór silosu bez dzielenia dostawy | Spośród czynnych silosów przyjmujących dany gatunek wybierz najmniejszy wolny zapas miejsca po przyjęciu całego kursu. Uwzględnij wcześniej zarezerwowaną pojemność. | GrainSilo |
| B-2712 | Pierwsze wolne stanowisko wysypu | Znajdź najwcześniejszą ciągłą lukę na pełny rozładunek od przyjazdu do zamknięcia wśród stanowisk o zgodnym kierunku wyładunku. Zwróć czas oczekiwania. | GrainPit |
| B-2713 | Masa po suszeniu | Oblicz masę po zejściu do docelowej wilgotności z zachowaniem suchej masy. Zaokrąglij wynik w dół do kg, wykaż różnicę. Nie zwiększaj masy suchej dostawy. | GrainDrying |
| B-2714 | Rozbieżność między kwitami netto | Porównaj masę nadaną i odebraną. Zwróć różnicę ze znakiem odbiór minus nadanie oraz przekroczenie tolerancji względnej od dodatniej masy nadanej bez zaokrągleń. | GrainVariance |
| B-2715 | Ile zostało do zamknięcia kontraktu? | Zsumuj zaakceptowane kwity danego kontraktu raz na ID. Pomiń odrzucone, zgłoś sprzeczne duplikaty. Rozdziel brak i nadwyżkę względem celu. | GrainContract |
