# S91 · Fala 96 · Części do warsztatów wypożyczalni rowerów na Podlasiu

Propozycja rozwija S49 o zaopatrzenie serwisów. Gracz kompletuje części, planuje kurs przed wydaniem rowerów grupie i rozlicza zwroty. Każdy model działa samodzielnie na danych wywołującego. Kolejność opisuje przebieg kursu. Integracja z grą wymaga osobnego zadania.

Model Game.Gameplay.MODEL w czystym C# z typami zagnieżdżonymi. Dla kursu paletowego najpierw CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown lub Incompatible zwróć werdykt bez wyniku. Poza CargoFit tylko biblioteka standardowa. Nie zmieniaj wejść. Rozróżnij błędne dane i niewykonalność. Sprawdź ID, zduplikowane definicje, zakresy i przepełnienia. Zachowaj kolejność zdarzeń, pozostałe remisy rozstrzygaj po ID ordinal. Jednostki to mm, g, ml, grosze i ciągłe minuty symulacji. Parametry z danych, przykłady WORKING_VALUE.

D102 obowiązuje w całej fali. PLN, stała cena paliwa z ustawień, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedna firma na profil i raport o północy symulacji. Bez zapisu gry, UI, AI, świata, KTL, kierownic i migracji. D107 wymaga testów offline i przygotowania NUnit EditMode do zbiorczego odbioru.

## B-7201 · Opony do napraw · VeloPartsTires

Dla zleceń w kolejności priorytetu dobierz opony o identycznej średnicy osadzenia i szerokości z domkniętego zakresu. Zużywaj najpierw najwęższe, wydawaj całe zlecenia. Zwróć przydział i braki. Sprawdź zachowanie zapasu po odmowie.

## B-7202 · Dętki z odpowiednim wentylem · VeloPartsTubes

Dla jednego rozmiaru koła przydziel pojedyncze dętki do obręczy o różnych minimalnych długościach wentyla. Rozpatruj minima malejąco, wybieraj najkrótszy pasujący wentyl wymaganego typu. Podaj nieobsłużone ID. Sprawdź równość i niewłaściwy typ.

## B-7203 · Paczki szprych · VeloPartsSpokes

Dla każdego koła zsumuj zapotrzebowanie lewej i prawej strony według długości szprych. Pakiety można dzielić między koła jednej filii. Podaj minimalną liczbę pełnych paczek i resztę sztuk na filię i długość. Sprawdź identyczne strony i zakaz współdzielenia między filiami.

## B-7204 · Cięcie pancerzy linek przed wysyłką · VeloPartsCable

Dla podanej kolejności odcinków wybieraj szpulę właściwego rodzaju z najmniejszą resztą po cięciu. Uwzględnij stratę materiału przy każdym cięciu. Podaj plan, reszty i niezrealizowane odcinki. Sprawdź zakaz łączenia końcówek oraz dokładne zużycie.

## B-7205 · Zestawy łańcuchów i spinek · VeloPartsChains

Dla każdej rolki o podanej zgodności oblicz liczbę kompletnych zestawów dla jednego modelu. Od liczby ogniw gotowego łańcucha odejmij jedno na osobną spinkę. Sumę ogranicz zapasem zgodnych spinek. Zwróć maksymalną liczbę zestawów. Sprawdź niewystarczające reszty z dwóch rolek i brak spinek.

## B-7206 · Komplety klocków do wysyłki · VeloPartsBrakes

Dla każdego modelu roweru podano kod pary na przód i tył. Przetwarzaj listę napraw w kolejności. Rezerwuj obie pary albo żadną. Zwróć obsłużone naprawy i stan końcowy. Sprawdź ten sam kod na obu osiach przy jednej dostępnej parze.

## B-7207 · Paleta obręczy · VeloPartsRims

Dla stosu jednakowych obręczy pierwsza zajmuje pełną wysokość, każda następna dodaje podany skok. Uwzględnij podstawę, pokrywę i tarę. Podaj maksymalną liczbę przy limitach masy i wysokości oraz liczbę palet na partię. Sprawdź miejsce wyłącznie na pierwszą i brak miejsca nawet na nią.

## B-7208 · Skrzynie z przegrodami · VeloPartsBins

Dla każdej filii pakuj części jednego kodu do osobnych przegród o pojemności zależnej od kodu. Skrzynia mieści podaną liczbę przegród tej samej filii. Podaj minimum skrzyń i wolne przegrody. Sprawdź dwa niepełne kody i ostatnią pełną skrzynię.

## B-7209 · Czy zdążymy przed wyjazdem grupy · VeloPartsCutoff

Od godziny wydania rowerów odejmij czas kolejnych napraw na jednym stanowisku, rozładunku i przejazdu. Dla każdej filii porównaj najpóźniejszy wyjazd bezpośredni z gotowością palety. Podaj zapas lub spóźnienie w minutach. Sprawdź przejście przez północ i zerowy zapas.

## B-7210 · Dodatkowy odbiór w hurtowni · VeloPartsDetour

Spośród podanych objazdów między dwoma punktami wybierz ten, który pokrywa najwięcej całych brakujących pozycji zamówienia i pozwala zdążyć do serwisu. Uwzględnij oczekiwanie na otwarcie i koniec obsługi do zamknięcia. Przy remisie wybierz wcześniejszy dojazd. Sprawdź objazd z większym zapasem po terminie i brak korzyści.

## B-7211 · Zamiana dostaw między warsztatami · VeloPartsSwap

Dwie filie dostały swoje skrzynie oraz część skrzyń sąsiada. Z manifestu i skanów podaj listy przewozów korygujących w obie strony, osobno brakujące i obce ID. Sprawdź brak skanu, obcą skrzynię i sprzeczne lokalizacje jednego ID.

## B-7212 · Wstrzymana seria części · VeloPartsRecall

Na podstawie zawartości zaplombowanych skrzyń i listy wstrzymanych par kod–partia wyłącz całe skrzynie z wydania. Podaj powody dla każdej oraz liczbę dobrych sztuk zatrzymanych razem z wadliwymi. Sprawdź ten sam numer partii innego kodu i kilka trafień w jednej skrzyni.

## B-7213 · Wypożyczone narzędzia serwisowe · VeloPartsLoan

Z historii wydań i zwrotów zestawów narzędzi do chwili kontroli włącznie wyznacz otwarte wypożyczenia, filię oraz minuty po terminie. Odrzuć zwrot z obcej filii i podwójne wydanie. Sprawdź ponowne wydanie po zwrocie i kontrolę dokładnie w terminie.

## B-7214 · Zwrot zużytych piast · VeloPartsCores

Dopasuj zaakceptowane zwroty do najstarszych nierozliczonych sztuk tego samego kodu i filii z wpłaconą kaucją. Zwróć kwotę zwrotu według pierwotnych stawek i nadmiar sztuk bez pokrycia. Sprawdź zmianę stawki, odrzuconą partię i częściowe rozliczenie.

## B-7215 · Czy opłaca się pilny kurs po części · VeloPartsRush

Porównaj podaną premię za terminowe dowiezienie z dodatkowym kosztem paliwa i opłat drogowych względem planu. Dla dodatkowych ml i groszy za litr zaokrąglij koszt raz do grosza, połówki w górę. Zwróć wynik netto i zalecaj kurs tylko przy dodatnim wyniku i dotrzymanym terminie. Sprawdź próg rentowności i utratę premii po terminie.
