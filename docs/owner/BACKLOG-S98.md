# S98 · Fala 103 · Kurs naprawczy do podlaskich pracowni witraży

Uzupełnienie fabularne S74. Gracz planuje wizyty po zgłoszeniu wady, wymienia kwatery i rozlicza kurs. Każde zadanie przyjmuje własne dane scenariusza. Podłączenie do gry pozostaje osobnym etapem.

Czysty C# w Game.Gameplay, typy pomocnicze zagnieżdżone. Jedyna zależność poza biblioteką standardową to Gameplay/CargoFit.cs. Dla kursu ze stojakami paletowymi najpierw CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown lub Incompatible zwróć werdykt bez wyniku operacji. Oddziel błędne dane od braku rozwiązania. Sprawdź ID, zakresy, duplikaty definicji i przepełnienia. Nie modyfikuj wejścia. Zachowaj kolejność zdarzeń, pozostałe remisy rozstrzygaj po ID ordinal. Jednostki to mm, g, grosze i ciągłe minuty symulacji. Okna [od, do) pozwalają zakończyć obsługę na granicy. Wszystkie limity z danych gry, przykłady WORKING_VALUE.

D102 obowiązuje w całej fali. PLN, stała cena paliwa z danych, oferty stałego klienta po 3 udanych opłaconych dostawach, jedna firma na profil i raport o północy symulacji. Bez zapisu gry, UI, AI, świata, KTL, kierownic i migracji. D107 wymaga testów offline i przygotowania NUnit EditMode do zbiorczego odbioru.

## B-7901 · Które okna wymagają wizyty · PaneRescueRecall

Po zgłoszeniu wadliwej partii spoiwa przejdź od ID partii przez kwatery do ostatnich miejsc montażu. Zwróć listę wizyt po adresach z ID kwater. Odłączone elementy pokaż osobno.

Próby — Przeniesienie do innego budynku, demontaż, dwie kwatery pod jednym adresem.

## B-7902 · Strona ekspozycji · PaneRescueMirror

Dla siatki ID widzianej od wnętrza sprawdź zdjęty przy odbiorze spis od zewnątrz. Odwróć kolumny w każdym wierszu i wskaż pierwszą różnicę w kolejności odczytu odbiorcy.

Próby — Niesymetryczny wzór, pojedyncza kolumna, nierówne wiersze.

## B-7903 · Tymczasowe osłony · PaneRescuePatch

Przydziel osłony do otworów o wspólnej wysokości. Każda osłona może zakryć jeden otwór o szerokości nie większej od niej. Obsłuż najszersze otwory najpierw, dobierając najwęższą wystarczającą osłonę. Podaj braki.

Próby — Niedobór dużych osłon, równe szerokości, brak zapasu.

## B-7904 · Wymiana na miejscu · PaneRescueSwap

Dla kolejki wymian wyznacz minimalną liczbę wolnych gniazd na starcie. Najpierw zabezpiecz w aucie zdemontowane kwatery, potem zwolnij gniazda po nowych. Podaj pierwszy punkt największego zapotrzebowania.

Próby — Więcej zwrotów niż wymian, tylko dostawa, szczyt przed wydaniem.

## B-7905 · Równowaga stojaka · PaneRescueBalance

Po każdej operacji dodania lub zdjęcia skrzyni z lewej albo prawej strony oblicz różnicę momentów mas względem osi z danych g i mm. Wskaż pierwszy krok powyżej limitu bezwzględnego i cięższą stronę.

Próby — Równe momenty różnych mas, limit chwilowo przekroczony, zdjęcie obcej skrzyni.

## B-7906 · Dodatkowe zgłoszenie · PaneRescueDetour

Sprawdź każdą lukę między postojami planu z ustalonym wyjazdem. Wstaw wizytę naprawczą i przelicz oczekiwanie oraz obsługę do końca według skierowanej macierzy czasów i okien. Wybierz najwcześniejszy powrót, potem najwcześniejszą lukę.

Próby — Zapas czasu znika podczas oczekiwania, brak połączenia, spóźnienie dopiero na końcu.

## B-7907 · Dojazd do dziedzińca · PaneRescueGate

Sprawdź każdą bramę trasy względem wysokości załadowanego auta i szerokości z lusterkami z doliczeniem marginesu po obu bokach i u góry. Zwróć pierwszą blokadę i niedobory obu wymiarów. Brak pomiaru oznacz osobno.

Próby — Styk na granicy, węższa druga brama, brak wysokości.

## B-7908 · Wybór łagodniejszej drogi · PaneRescueRoad

Odrzuć trasy docierające po terminie. Pozostałe porównaj po sumie długości odcinków powyżej progu nierówności ze scenariusza, potem po czasie. Pokaż koszt czasowy względem najszybszej terminowej trasy.

Próby — Próg osiągnięty dokładnie, gładki objazd spóźniony, brak trasy.

## B-7909 · Rejestr wstrząsów · PaneRescueShock

Z próbek o rosnącym czasie i całkowitym odczycie czujnika połącz kolejne przekroczenia progu w epizody. Odczyt w normie albo odstęp powyżej limitu rozdziela epizody. Podaj początek, ostatnią próbkę i maksimum każdego.

Próby — Luka na granicy, przerwa w pomiarze, epizod na końcu.

## B-7910 · Kontrola po wstrząsie · PaneRescueHold

Odtwórz stan skrzyń z dziennika załadunku, alarmów całego auta, kontroli pojedynczej skrzyni i wydań. Alarm blokuje aktualny ładunek do pozytywnej kontroli. Odmów wydania z blokadą i zachowaj skrzynię.

Próby — Załadunek po alarmie, ponowny alarm po kontroli, próba wydania dwukrotnie.

## B-7911 · Spotkanie z ekipą · PaneRescueCrew

Znajdź najwcześniejszy ciągły przedział po przyjeździe kierowcy, gdy dziedziniec jest otwarty i dostępna jest wymagana liczba różnych monterów. Łącz stykające się dyżury, dopuszczaj zmianę składu.

Próby — Nakładające się dyżury tej samej osoby, zmiana bez przerwy, koniec o zamknięciu.

## B-7912 · Przerwa na deszcz · PaneRescueDryDock

Dla kolejki skrzyń o różnych czasach przenoszenia znajdź najwcześniejsze starty w suchych okresach okna odbioru. Scal zachodzące opady. Nie przerywaj pojedynczego przenoszenia i nie wyprzedzaj. Zwróć nieobsłużony ogon.

Próby — Deszcz od chwili zakończenia, opad przez całe okno, krótka skrzynia za długą.

## B-7913 · Powrót do pracowni · PaneRescueRepair

Z uszkodzonych kwater wybierz podzbiór do naprawy w dostępnym czasie jednej pracowni. Maksymalizuj liczbę całkowicie przywróconych okien, potem minimalizuj czas i wybierz leksykograficznie najmniejszą listę ID okien. Pomiń okna bez uszkodzeń.

Próby — Kilka usterek jednego okna, równy koszt, brak czasu.

## B-7914 · Kaucje za stojaki · PaneRescueDeposit

Rozlicz po ID wydania i zwroty stojaków. Pierwszy poprawny zwrot uwalnia dokładnie kwotę pobraną przy wydaniu, niezależnie od późniejszej taryfy. Pokaż zwroty, saldo zatrzymane i anomalie.

Próby — Powtórka zwrotu, obcy stojak, zmiana taryfy między wydaniem a zwrotem.

## B-7915 · Rozliczenie kursu · PaneRescueLedger

Rozdziel przychody z opłaconych dostaw i koszt zakupów paliwa na dni symulacji według chwili zdarzenia. Licz całe litry po stałej cenie w groszach z danych. Pokaż wynik każdego dnia z operacjami i pierwszy moment uprawnienia klienta po trzeciej różnej udanej opłaconej dostawie w całej historii.

Próby — Płatność o północy, zdublowana płatność tej samej dostawy, dwaj klienci i nieudany kurs.
