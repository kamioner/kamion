# S41 · Przeprawa promowa z ładunkiem paletowym

Propozycja fali 46. Gracz wybiera rejs, sprawdza miejsce i koszty, a po zmianie planu ocenia termin dostawy. Zakres obejmuje modele dla obu skórek D105. Podłączenie do widoków i wprowadzenie przepraw na mapę pozostają poza falą.

Wszystkie karty można uruchomić równolegle. Wspólny odczyt z Gameplay/CargoFit.cs na d3589a9100. Wymagane Pallets, dla B-2214 również Refrigeration. Czas w minutach symulacji od wspólnej epoki, przedziały półotwarte. Ceny z danych w groszach PLN. D107 obowiązuje.

| Karta | Model | Pytanie gracza | Zakres | Próby offline |
|---|---|---|---|---|
| B-2201 | FerrySailing | Którym promem zdążę odpłynąć? | Wybierz najwcześniejszy czynny rejs na wskazanej relacji z odprawą zamykaną najwcześniej w chwili dojazdu. Remis rozstrzyga ID. | odwołany pierwszy rejs, dojazd na styk, brak połączenia |
| B-2202 | FerryGate | Kiedy wjechać na odprawę? | Z okna odprawy i czasu obsługi wylicz oczekiwanie przed otwarciem i zapas do zamknięcia po obsłudze. | przyjazd przed otwarciem, koniec na styk, ujemny zapas |
| B-2203 | FerryLane | Który pas przyjmie zestaw? | Odfiltruj zamknięte pasy oraz zbyt krótkie wolne odcinki. Wybierz najmniejszy wystarczający odcinek z wymaganym odstępem w mm. | dokładne dopasowanie, brak miejsca, remis ID |
| B-2204 | FerryDeck | Na którym pokładzie zmieści się zestaw? | Porównaj wysokość, szerokość w mm i masę w kg z limitami każdego pokładu. Zwróć wszystkie przekroczenia z różnicami. | równość granic, dwa przekroczenia, niepełny limit |
| B-2205 | FerryQueue | Ile potrwa oczekiwanie przy bramkach? | Przypisz pojazdy z kolejki FIFO do najwcześniej wolnych otwartych bramek według czasów obsługi. Podaj start obsługi gracza na końcu kolejki. | różna dostępność, pusta kolejka, wszystkie zamknięte |
| B-2206 | FerryBooking | Czy rezerwacja obejmuje ten zestaw? | Porównaj ID rejsu, ciągnika i naczepy z biletem. Zwróć osobno brak danych i niezgodność każdego pola. | zmieniona naczepa, brak ID, pełna zgodność |
| B-2207 | FerryHold | Jak długo obowiązuje blokada miejsca? | Odtwórz stan jednej rezerwacji z historii założenia, potwierdzenia i anulowania. Niepotwierdzona wygasa w chwili limitu. Anulowanie kończy historię. | potwierdzenie przed limitem i w limicie, anulowanie po potwierdzeniu |
| B-2208 | FerryStandby | Czy wejdę z listy rezerwowej? | Przydziel wolne metry pokładu w mm według kolejności zgłoszeń. Zatrzymaj przy pierwszym za długim zestawie. Zwróć przyjętych i resztę długości. | krótszy za zablokowanym, pełne wykorzystanie, pusta lista |
| B-2209 | FerryFare | Ile kosztuje bilet na zestaw? | Dobierz pierwszy rosnący próg długości w mm obejmujący zestaw i dolicz opłatę za każdego dodatkowego kierowcę według taryfy w groszach. | równy próg, poza taryfą, kilku kierowców |
| B-2210 | FerryChange | Ile dopłacę do zmiany rejsu? | Oblicz saldo nowego biletu i opłaty za zmianę po odjęciu uznanego kredytu starego biletu. Rozdziel dopłatę i zwrot w groszach. | zwrot, zero, dopłata |
| B-2211 | FerryDischarge | Kiedy zjadę na ląd? | Na podstawie przybicia, otwarcia rampy i kolejności zjazdu jednym pasem oblicz koniec zjazdu wskazanego zestawu. Zacznij od późniejszej chwili. | opóźniona rampa, pierwszy i ostatni zestaw, brak ID |
| B-2212 | FerryDelay | Czy zdążę na dostawę po opóźnieniu? | Od końca okna dostawy odejmij prognozowane przybicie, czas zjazdu i dojazdu. Pokaż też zmianę zapasu względem planu. | wcześniejszy rejs, utrata całego zapasu, spóźnienie |
| B-2213 | FerryDiversion | W którym porcie zastępczym zakończę kurs najwcześniej? | Dla każdego otwartego portu dodaj do prognozy zejścia na ląd czas dojazdu do odbiorcy i uwzględnij otwarcie magazynu. Zwróć najwcześniejszy start rozładunku i ID portu. | oczekiwanie wyrównuje czasy, zamknięcie portu, brak trasy |
| B-2214 | FerryPower | Jak długo chłodnia będzie bez zasilania z promu? | Od przedziału rejsu odejmij sumę mnogościową okresów podłączenia. Podaj wszystkie luki i najdłuższą przerwę w minutach. | nakładanie, podłączenie poza rejsem, brak podłączenia |
| B-2215 | FerryDaySplit | Ile minut rejsu przypada na dzień raportu? | Przytnij przedziały rejsów jednego zestawu do dnia między północami symulacji. Zwróć minuty według rejsu i sumę, odrzuć nakładające się rejsy. | rejs przez północ, styk granic, konflikt rejsów |
