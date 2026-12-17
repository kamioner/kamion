# BACKLOG-S45 — dostawy nabiału z podlaskiej mleczarni

Propozycja g50. Niezależne modele decyzji gracza. Wspólna zależność CargoFit dla palet i chłodzenia. D102–107. Przykłady WORKING_VALUE. Integracja ekranów i zapisu poza falą.

| Karta | Model | Pytanie gracza | Wynik | Próba |
|---|---|---|---|---|
| B-2601 | DairyLot | Które partie zabrać? | Przydziel całe palety według najkrótszej ważności spełniającej minimalną trwałość przy odbiorze. Podaj niedobór. | Najstarsza partia wygasa w drodze. |
| B-2602 | DairySetpoint | Czy produkty mogą jechać razem? | Przetnij domknięte zakresy temperatur produktów i agregatu. Podaj nastawę najbliższą bieżącej lub sprzeczne ograniczenia. | Jeden punkt wspólny. |
| B-2603 | DairyPrecool | Kiedy zacząć załadunek? | Z różnicy temperatur i dodatniego tempa chłodzenia policz minuty w górę i pierwszy start mieszczący cały załadunek w oknie rampy. | Brakuje minuty. |
| B-2604 | DairyRows | Co blokuje rozładunek? | Dla stosu od drzwi i kolejności sklepów wskaż pierwszy postój wymagający przestawienia cudzych palet oraz ich ID. Usuwaj wydane palety z kopii. | Blokada dopiero na drugim postoju. |
| B-2605 | DairyCrates | Ile pustych skrzynek zabiorę? | Z wolnych miejsc po rozładunku, pojemności stosu, masy skrzynki i udźwigu oblicz maksymalny odbiór oraz resztę. | Masa ogranicza ostatni stos. |
| B-2606 | DairySeal | Czy plomba się zgadza? | Sprawdź sekwencję kontroli numeru, uprawnionego otwarcia i ponownego plombowania przed odjazdem. Podaj pierwszy błąd i oczekiwany numer. | Wraca stary numer. |
| B-2607 | DairyDoors | Jak długo drzwi były otwarte? | Przytnij otwarcia obu drzwi do postoju, policz długość sumy przedziałów i chwilę wyczerpania limitu. | Jedno otwarcie zawiera drugie. |
| B-2608 | DairyRecorder | Czy zapis jest ciągły? | Uporządkuj próbki temperatury i wskaż pierwszą lukę większą od tolerancji, także przy wyjeździe i przyjeździe. Odrzuć sprzeczne duplikaty. | Luka równa tolerancji. |
| B-2609 | DairyExposure | Które palety wymagają kontroli? | Z odcinków stałej temperatury zsumuj minuty poza zakresem każdej palety podczas jej przewozu. Wskaż przekroczenie limitu lub brak danych. | Skok po wydaniu palety. |
| B-2610 | DairyReserve | Czy starczy energii na kolejkę? | Odejmij rezerwę i koszt dalszej jazdy w Wh. Z dodatniej mocy postoju w W wylicz pełne minuty oczekiwania w dół lub deficyt Wh. | Pozostaje dokładnie rezerwa. |
| B-2611 | DairySwap | Zamienić kolejność sklepów? | Porównaj oba kursy do dwóch sklepów z kierunkowymi czasami jazdy, oczekiwaniem i obsługą. Minimalizuj sumę spóźnień zakończenia, potem czas powrotu. | Krótszy kurs ma większe spóźnienie. |
| B-2612 | DairyRecall | Gdzie trafiła wycofana partia? | Z manifestu i wydań wylicz ID palet danej partii według sklepu oraz nadal na aucie. Odrzuć podwójne wydanie. | Sklep dostał różne partie. |
| B-2613 | DairyRefusal | Co wraca po odmowie? | Uzgodnij przyjęte i odrzucone ilości według pozycji dostawy. Oddziel zwroty z powodem od ilości bez decyzji. Odrzuć nadmiar. | Częściowa decyzja. |
| B-2614 | DairyRecovery | Gdzie oddać zwrot? | Wybierz punkt obsługujący rodzaj zwrotu z miejscem na całość. Minimalizuj czas zakończenia z oczekiwaniem na otwarcie, przed terminem partii i w oknie punktu. | Najbliższy punkt za mały. |
| B-2615 | DairyDeposit | Ile kaucji pozostało? | Do salda początkowego sztuk dodaj wydania i odejmij zwroty według typu opakowania. Oblicz saldo w groszach ze stawek z danych bez księgowania. | Odrzuć nadmiar zwrotów jednego typu mimo dodatniej sumy. |
