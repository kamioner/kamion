# Kamion · inwentarz widoków

P0 oznacza podstawowy przebieg, P1 uzupełnienia, P2 rezerwę. Priorytet projektowy nie przesądza o dostępności w buildzie. Klasy wskazują punkt integracji, B oznacza backlog S21–23 lub powiązaną kartę, Brief oznacza propozycję właściciela. Wspólne okna występują raz. HudTexts jest w Input/Display/HudModel.cs. W archiwum triage16–19 są m.in. firma, lustra, petla i wizyty. Brak osobnego triage15 w dostępnym katalogu.

|Ekran|Cel|Dane|Akcje|Źródło|P|
|---|---|---|---|---|---|
|Menu główne|Rozpoczęcie|firma, saldo, miejsce, ładunek|kontynuuj, pierwszy kurs, nowa gra, jazda swobodna, zmień firmę, ustawienia, informacje, wyjście|MainMenuModel, MainMenuSession|0|
|Tytuł|Rozpoczęcie|profil, światło, jakość, FPS|wznów, plac, opcje, wyjdź|BootMenu, StartMenuOptions|0|
|Wybór regionu|Wybór startu|grupa, dostępność, tranzyt|zmień grupę, jedź|BootMenu, B-321|0|
|Nowy profil|Założenie firmy|kierowca, nazwa jednej firmy|utwórz, anuluj|B-324|0|
|Profile|Rozdzielenie karier|firma, saldo, ostatnia jazda|wybierz, dodaj|D102|0|
|Zapis|Zachowanie kursu|czas, region, zestaw|zapisz, potwierdź nadpisanie|B-306|0|
|Wczytanie|Wznowienie|wersja, punkt, brak regionu|wczytaj, wróć do bazy|B-307/320/321|0|
|Pierwsza jazda|Nauka placu|kroki, przypisania|dalej, pomiń|B-218|0|
|Grafika|Dobór obrazu|monitor, jakość, FPS|testuj, przywróć po czasie|PcSettingsPanel, B-162/225|0|
|Dźwięk|Ustawienie miksu|GPS, UI, kabina, plac|reguluj, wycisz|PcSettingsTexts, B-232/340|0|
|Sterowanie|Wybór wejścia|pad, mysz, kamera|zmień czułość|ControlSettingsPanel|0|
|Przypisania|Zmiana klawiszy|nasłuch, konflikt, utrata pada|przypisz, anuluj|InputBindingsPanel, B-189|0|
|Kierownica|Kalibracja|osie, pedały, strefy|testuj na postoju|B-190/191/342|0|
|Lusterka|Widoczność|profil, kąty, rozmiar, podgląd|ustaw, resetuj|B-341, ADR 0283|0|
|Rozgrywka|Dostosowanie HUD|skala, kabina, dotyk, lista|zmień tryb, zapisz|PcSettingsTexts, B-442|0|
|Język|Lokalizacja|dostępne teksty|wybierz|Brief, HudTexts|1|
|Informacje|Atrybucje|autorzy, licencje|przewiń, wróć|AboutPanel|0|
|Pulpit|Plan zmiany|kurs, saldo, pojazd|otwórz moduł, rusz|D102, Brief|0|
|Oferty|Porównanie|trasa, masa, fracht, koszt|sortuj, filtruj, pokaż na mapie|B-316/424/438|0|
|Klienci|Odblokowanie ofert|opłacone dostawy, próg 3|pokaż oferty|B-323|0|
|Mapa|Plan pętli|graf, most, wizyty, postęp|dodaj postój, usuń cel, porównaj|B-222/337/416/437/438|0|
|Finanse|Kontrola wyniku|PLN, paliwo, wpływy|zmień okres|B-322/424|0|
|Raport dnia|Zamknięcie doby|saldo o 00:00|otwórz szczegóły|B-325|0|
|Historia|Audyt przewozu|kwity, odbiorcy|filtruj, otwórz|B-305/343|0|
|Ciągnik|Przegląd|stan, paliwo, szkody|wybierz serwis|Brief|1|
|Serwis|Naprawa|usterki, wycena|zatwierdź|Brief|1|
|Tankowanie|Zakup|litry, stała cena z danych|tankuj, przerwij|B-310/333|0|
|Manifest|Kontrola zestawu|naczepa, masa, osie, chłodnia|obejrzyj rozkład|B-318/420/432|0|
|Poczta|Kontakt|nadawca, oferta|czytaj, przejdź|Brief|1|
|Radio|Odsłuch|stacja, poziom|wybierz, wycisz|Brief|1|
|Zdjęcia|Kadrowanie|kamera, album|ukryj HUD, zapisz|Brief|1|
|Minimalny|Jazda|bieg, prędkość, limit, ISO|rozwiń I|DrivingHud.Desktop|0|
|Rozszerzony|Kontrola|obroty, tempomat, retarder, paliwo, czas pracy, osie|zwiń, panel|HudModel, B-312, Brief|0|
|Kabina|Odczyt przyrządów|klaster, DIN, zegar, GPS|przełącz widok|CabScreens, DinLayout|0|
|Ostrzeżenia|Reakcja|ABS, hamulec, ciśnienie, odmowa biegu, skrajnia|usuń przyczynę|HudTexts, B-230/326|0|
|GPS|Prowadzenie|manewr, metry, wieś, ETA, objazd|otwórz mapę|MiniMapView, B-231/436|0|
|Kamery i lustra|Obserwacja|kabina, zza, cofanie, boki|zmień kamerę, profil|MirrorGlassImage, ADR 0283|0|
|Telefon|Jazda 20:9|skręt, pedały, bieg|dotknij, przytrzymaj|TouchWidgets|0|
|Zdarzenia drogowe|Orientacja|kolejka, zator, objazd|czekaj, zmień trasę|D103, B-334/335|0|
|Postój|Przerwa|miejsce, czas|odpocznij, wznów|B-309/332|0|
|Trening|Ćwiczenia|sprzęgło, cofanie|powtórz|B-327/328|1|
|Panel techniczny|Testy|telemetria, scenariusz|przełącz nakładkę|DiagnosticsOverlay, MenuOverlayBoard|1|
|Przyjęcie|Rezerwacja|warunki, miejsce|przyjmij, wróć|B-316|0|
|Dojazd|Odnalezienie bramy|wjazd, zatoka|prowadź do rampy|B-308/313|0|
|Sprzęg|Podjęcie|ID, zatrzask|połącz, sprawdź|B-302/314/317|0|
|Rampa|Ustawienie|kąt, metry, obrys, blokada|koryguj, zatrzymaj|B-303/336|0|
|Załadunek|Odbiór|manifest, postęp|potwierdź|B-318|0|
|Czynności|Obsługa padem|dostępne kroki, przyczyna blokady|wybierz|B-301/338|0|
|Rozładunek|Oddanie|postojowy, pozycja|rozładuj|B-304/319|0|
|Kwit|Rozliczenie|PLN, koszt, wynik|zamknij, historia|B-305/424|0|
|Ocena klienta|Informacja zwrotna|uwagi, liczba wypłat|dalej|Brief, B-323|1|
|Ładowanie|Start świata|region, etap|wróć przy błędzie|BootMenu, Brief|0|
|Streaming|Ciągłość|gotowość portalu|czekaj tylko przy blokadzie|B-415, WorldStreamer|0|
|Pauza|Przerwa|aktywny kurs|wznów, opcje, zapisz|UiFocus, Brief|0|
|Mandat|Wyjaśnienie|powód, kwota|obejrzyj po zatrzymaniu|Brief|1|
|Dialog|Ochrona decyzji|skutek, wybór|anuluj, potwierdź|B-162, Brief|0|
|Powiadomienie|Sygnał|wynik operacji|otwórz na postoju|Brief|0|
|Błąd zapisu|Ochrona danych|zawieszony zapis, wersja|ponów, zachowaj poprzedni|B-307/320|0|
|Odzyskanie planu|Powrót do trasy|ostatnia pełna lista|przywróć|B-441|0|
|Kadra|Rekrutacja|kandydat, stawka|zatrudnij|Brief|2|
|Garaże|Rozbudowa|lokalizacja, miejsca|kup|Brief|2|
|Salon|Zakup pojazdu|model, cena|porównaj|Brief|2|
|Tuning|Konfiguracja|części, suma|przymierz, zatwierdź|Brief|2|
|Umiejętności|Rozwój|poziom, warunki|wybierz|Brief|2|
|Osiągnięcia|Postęp|cele, stan|filtruj|Brief|2|
|Sieć|Sesja|uczestnicy, połączenie|dołącz, wyjdź|Brief|2|
|Województwa|Rozszerzenia|regiony, dostęp|wybierz na mapie|Brief|2|
|Cel przychodu|Plan firmy|cel PLN, wykonanie|ustaw, zmień|B-425|1|
|Fracht powrotny|Ograniczenie pustych kursów|oddział, zwroty, marża|porównaj, przyjmij|B-406/419/421|1|
|Plan wielu odbiorów|Zbiórka mleka|stanowiska, kolejność, chłodnia|dodaj wizytę, zapisz objazd|B-408/414/420/422|1|
|Rampa boczna|Podjazd pod wiatę|strona, obrys|wybierz stanowisko|B-409|1|
|Wybór miejsca|Postój i tankowanie|wylot, strona wlewu, maksymalny koszt|wskaż stanowisko|B-407/426/427|1|
|Rejestr kontrahenta|Powtarzalność kursów|oddziały, daty wizyt|filtruj, pokaż powrót|B-405/423|1|
