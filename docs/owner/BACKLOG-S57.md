# S57 · Fala 62 · Z podlaskiego sadu do tłoczni

Propozycja kursów z paletowymi skrzyniami jabłek. Gracz wybiera odbiór, pilnuje terminu tłoczenia i rozlicza zwroty. Poniżej niezależne modele decyzji, bez integracji ekranów. Dane scenariuszy WORKING_VALUE. D102–107 bez zmian. Jedyna zależność w grze to Game.Gameplay.CargoFit.Check z Pallets, sprawdzona na main a7e8a8be90.

## B-3801 · Skrzynie na poranny zbiór (OrchardPressBins)

Dla każdego sadu odejmij od prognozy w kg pojemność dostępnych pustych skrzyń. Wyznacz liczbę dodatkowych skrzyń z zaokrągleniem w górę i łączny niedobór w magazynie. Sprawdź dokładną wielokrotność i kilogram ponad nią.

## B-3802 · Odbiór przed zamknięciem sadu (OrchardPressGate)

Z bieżącej minuty, dojazdu, godzin otwarcia i czasu załadunku oblicz oczekiwanie i najwcześniejszy wyjazd. Wybierz pierwszy osiągalny przedział nawet przy nieuporządkowanych danych. Wyjazd w chwili zamknięcia jest dozwolony.

## B-3803 · Wybór partii według odmiany (OrchardPressVariety)

Pokryj zamówienie w pełnych skrzyniach jednej odmiany partiami od najstarszej daty zbioru. Zwróć pobrania według ID i niezaspokojoną ilość. Pomiń partie objęte blokadą. Sprawdź zapas wystarczający tylko po doliczeniu innej odmiany.

## B-3804 · Ważenie przy wyjeździe (OrchardPressScale)

Od masy zestawu po załadunku odejmij masę pustego pojazdu i tary opakowań według typu i liczby. Porównaj netto z kwitem sadu w granicach podanej tolerancji bezwzględnej. Pokaż znak różnicy, odrzuć ujemne netto, sprawdź oba końce tolerancji.

## B-3805 · Dobór całych palet do kursu (OrchardPressLoad)

Spośród niepodzielnych palet wybierz podzbiór maksymalizujący kg owoców przy limicie miejsc i kg brutto. Przy remisie preferuj mniejsze brutto, potem leksykograficznie najmniejszą posortowaną listę ID. Podaj złożoność i przetestuj przypadek, w którym najcięższa paleta przegrywa z parą.

## B-3806 · Kolejność rozładunku skrzyń (OrchardPressAccess)

Dla rzędów podanych od drzwi w głąb i kolejności punktów zrzutu wypisz obce palety wymagające tymczasowego zdjęcia przy każdym postoju. Po postoju odtwórz kolejność pozostałych. Sprawdź wielokrotne zdejmowanie tej samej palety i nieznany punkt.

## B-3807 · Zapas czasu do tłoczenia (OrchardPressDeadline)

Z minuty zbioru i dopuszczalnego wieku każdej partii oraz wspólnej prognozy rozpoczęcia tłoczenia wylicz podpisany zapas minut i najbardziej zagrożoną partię. Zero oznacza terminowość. Uwzględnij przejazd przez północ i odrzuć zbiór po prognozie.

## B-3808 · Kolejka pod wywrotnicą (OrchardPressIntake)

Przydziel auta w kolejności przyjazdu do najwcześniej dostępnej zgodnej wywrotnicy według typu skrzyni. Uwzględnij początkowe zajęcie i czas obsługi auta. Zwróć stanowisko, start i koniec lub brak zgodności. Sprawdź jednoczesne przyjazdy i zwolnienie w minucie przyjazdu.

## B-3809 · Wolna pojemność zasobnika (OrchardPressHopper)

Od początkowego stanu zasobnika przetwarzaj chronologicznie pobory tłoczni i proponowane zrzuty aut w kg. Najpierw pobory, maksymalnie do stanu. Przyjmuj zrzut tylko w całości. Wykaż odrzucone zrzuty i niezrealizowany pobór. Sprawdź granicę pojemności i brak zmiany po odmowie.

## B-3810 · Rozdział owoców po kontroli (OrchardPressGrade)

Z wyniku próbki podziel partie na przyjęte, do ponownej kontroli i odrzucone według dwóch rosnących progów udziału wad w promilach. Równość przechodzi do surowszej grupy. Porównuj bez zaokrąglania, sumuj kg grup i odrzuć próbkę pustą lub z nadmiarem wadliwych sztuk.

## B-3811 · Oddzielne tłoczenie dla gospodarstw (OrchardPressBatch)

W kolejności dostaw łącz wyłącznie sąsiednie partie jednego właściciela do pojemności wsadu w kg. Nadwyżka zaczyna następny wsad. Zwróć przypisanie kg z partii do wsadów. Sprawdź zachowanie masy, zmianę właściciela i powrót pierwszego po przerwie.

## B-3812 · Opakowania na sok z własnych jabłek (OrchardPressJuice)

Z kg owoców i uzysku ml na kg oblicz objętość soku. Napełnij wyłącznie pełne opakowania jednego rozmiaru do limitu dostępnych sztuk. Rozdziel pozostałość na brakujące pełne opakowania i końcówkę w ml. Sprawdź zerowy zapas i dokładne napełnienie.

## B-3813 · Powrót z wytłokami (OrchardPressPulp)

Porównaj oferty odbiorców wytłoków w zamkniętych pojemnikach na paletach. Dla każdej oferty sprawdź minimalną i maksymalną liczbę pojemników, dostępny zapas i miejsca na aucie. Wybierz najwyższą kwotę za przyjęte sztuki po odjęciu podanego kosztu objazdu. Nie proponuj kursu bez dodatniego wyniku.

## B-3814 · Zwrot skrzyń do właściwego sadu (OrchardPressReturns)

Porównaj rejestr wydanych skrzyń z odczytami przy zwrocie według numeru seryjnego i sadu. Zwróć braki, obce i nieznane skrzynie oraz powtórne odczyty. Pierwszy poprawny odczyt rozlicza skrzynię tylko raz, także po wcześniejszej pomyłce w innym sadzie.

## B-3815 · Rozbieżności kwitu z rozliczeniem (OrchardPressReceipt)

Według ID dostawy zestaw kwity przyjęcia z pozycjami rozliczenia. Wylicz należność z przyjętych kg i stawki w groszach za kg oraz różnicę wypłata minus należność. Osobno pokaż brak kwitu i brak rozliczenia. Sprawdź zerową wypłatę oraz nadpłatę, bez księgowania.
