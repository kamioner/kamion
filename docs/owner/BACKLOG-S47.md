# S47 · Sadzonki z podlaskiej szkółki · fala 52

Propozycja dla gracza, który kompletuje palety, wybiera kolejność dostaw i rozlicza przyjęte sadzonki. Wszystkie limity pochodzą z danych scenariusza. Modele nie ustalają norm hodowlanych. Każdy działa samodzielnie po CargoFit.Check z wymaganiem Pallets. Integracja z ekranem zleceń pozostaje poza falą. D102–107, testy offline.

Karta | Model | Decyzja | Reguła | Próba graniczna
---|---|---|---|---
B-2801|NurseryOrigin|Wybór partii dla kwatery|Odfiltruj partie spoza listy dozwolonych par gatunek i pochodzenie. Zwróć zgodne ID i sumę sztuk.|Dwie dozwolone pary nie dopuszczają zamiany pochodzenia między nimi.
B-2802|NurseryBundles|Zamówienie pełnych wiązek|Dobierz najmniej pełnych wiązek jednego rozmiaru z zapasu do celu bez przekroczenia tolerancji nadwyżki. Podaj nadwyżkę.|Nadwyżka równa tolerancji i większa o sztukę.
B-2803|NurseryCells|Uzupełnienie tac|Zlicz żywe sadzonki z zajętych komórek po odjęciu oznaczonych strat i wyznacz niedobór względem zamówienia.|Odrzuć stratę w pustej komórce i powtórzony indeks w tej samej tacy.
B-2804|NurseryRelease|Zwolnienie partii po kontroli|Odtwórz ostatni werdykt dla każdej partii do chwili wyjazdu włącznie. Wydaj tylko zatwierdzone, osobno wskaż brak kontroli.|Cofnięcie zgody w chwili wyjazdu blokuje wydanie. Sprzeczne równoczesne wpisy są błędem.
B-2805|NurseryRack|Rozstaw półek na palecie|Dla kolejnych poziomów zsumuj maksymalne wysokości roślin na poziomie, grubości półek i wymagane prześwity. Wskaż pierwszy poziom ponad limit.|Najwyższa roślina poza pierwszą tacą, zestaw dokładnie pod limitem.
B-2806|NurseryWaterMass|Masa po podlaniu|Do zważonego zestawu dodaj masę zatrzymanej wody z różnic podano i odciekło na paletę. Zwróć zapas lub przeciążenie w gramach.|Odciek większy od dawki na jednej palecie mimo poprawnej sumy.
B-2807|NurseryIsolation|Rozdzielenie partii|Dla liniowego rzędu miejsc znajdź sąsiednie palety z zakazanymi parami grup w obu kierunkach. Puste miejsce rozdziela.|Odwrócona para i ta sama para oddzielona pustym miejscem.
B-2808|NurseryShade|Czas poza osłoną|Policz minuty bez osłony w oknie przewozu jako dopełnienie sumy zbiorów okresów osłonięcia. Zwróć przekroczenie limitu.|Nakładające się okresy wychodzą poza oba końce kursu.
B-2809|NurseryMist|Najbliższy postój na zraszanie|Z ostatniego zraszania i limitu przerwy wyznacz najpóźniejszy dostępny punkt na trasie, gdzie zabieg zakończy się w terminie. Uwzględnij otwarcie i czas obsługi.|Późniejszy punkt odpada przez oczekiwanie, wcześniejszy kończy dokładnie w terminie.
B-2810|NurseryUncover|Kolejność zdejmowania osłon|Dla stosu od góry wskaż obce palety wymagające chwilowego zdjęcia, aby wydać wszystkie palety bieżącego punktu. Zachowaj kolejność zdejmowania.|Obca paleta poniżej ostatniej wydawanej zostaje na miejscu.
B-2811|NurseryCrew|Przekazanie ekipie sadzącej|Wyznacz najwcześniejszy wspólny ciągły przedział obecności kierowcy i jednej ekipy na rozładunek. Scal stykające się zmiany tej samej ekipy.|Dwie różne ekipy nie mogą łącznie pokryć rozładunku.
B-2812|NurseryBuffer|Miejsce w zacienionym składzie|Od zajętości początkowej odtwórz przyjęcia i wydania palet do chwili dostawy. Wydania przed przyjęciami. Zwróć ile nowych palet można zostawić.|Jednoczesne wydanie zwalnia miejsce. Wcześniejszy ujemny stan jest błędem.
B-2813|NurseryRootLoss|Protokół uszkodzeń korzeni|Dla listy ID sadzonek oblicz liczbę odrzuconych jako sumę zbiorów uszkodzonych i przesuszonych. Podaj też część wspólną i przyjęte sztuki.|Ten sam identyfikator w obu grupach obniża odbiór tylko raz.
B-2814|NurseryRedirect|Przekierowanie odmowy|Spośród punktów przyjmujących dany gatunek i całą odmowę przed zamknięciem wybierz najmniejszy dodatkowy dystans w metrach. Zwróć punkt i dystans.|Najbliższy ma o jedno miejsce za mało, przyjazd w chwili zamknięcia odpada.
B-2815|NurseryInvoice|Wartość odebranych sadzonek|Wyceń przyjęte sztuki według ceny za tysiąc w groszach. Sumuj przed zaokrągleniem do grosza, połówki w górę. Bez księgowania.|Dwie pozycje po pół grosza dają razem grosz.
