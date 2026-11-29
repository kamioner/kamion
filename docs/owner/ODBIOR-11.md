# Odbiór buildu #11 na PC

[Co nowego w #11](CO-NOWEGO-11.md)

Przy każdym kroku zapisz `OK` albo `BŁĄD`. Przy błędzie dopisz objaw i użyj `Zbierz-logi.cmd` przed kolejnym startem gry. Klawisze podano dla domyślnych przypisań. [Jak zebrać logi i zrzuty](JAK-GRAC-PC.md#5-logi-dane-i-zrzuty)

1. **Paczka i start.** Rozpakuj paczkę i uruchom `Kamion-okno.cmd`. Zapisz sprzęt, sterownik grafiki oraz `gitSha` i `contentHash` z `build-id.json`. W **Informacje → OpenStreetMap** ma być dopisek o bazie nawigacji **ODbL 1.0**. Wskazany ZIP `kamion-nav-odbl.zip` ma leżeć obok `Kamion.exe` i dać się otworzyć. Przy błędzie zapisz zrzut ekranu lub folderu i log startu.
2. **Przypisania w menu startowym (Boot).** Otwórz **Ustawienia → Sterowanie → Przypisania klawiszy i pada…**. Szukaj nazw „Spacja” i „Strzałka w górę”. Przypisz akcji wolny klawisz, a jeśli masz pad, zmień też jedną akcję na stronie **Pad**. Zmiany mają pojawić się od razu. Przy błędzie zapisz zrzut, akcję i użyty klawisz lub przycisk.
3. **Zapis przypisań.** Zamknij grę i uruchom ponownie. Zmiany mają być widoczne w panelu i działać na **DrivingLab — plac testowy**. Przywróć poprzednie przypisania. Przy błędzie dołącz zrzut panelu i log jazdy.
4. **Lusterka w High.** W menu wybierz **Ustawienia → Grafika → Jakość grafiki → wysoka** i **Zastosuj**. W zakładce **Lusterka** opcja **Dolne okienka (klasa IV)** ma być włączona na świeżym profilu. Na placu wybierz kabinę (`C`) i włącz okienka (`L`), jeśli są wyłączone. Sprawdź oba główne i oba dolne obrazy. Przy błędzie zapisz zrzuty ustawień i kabiny oraz log.
5. **Wyłączenie dolnych okienek.** Wróć do menu (`Esc`). W **Ustawienia → Lusterka** wyłącz **Dolne okienka (klasa IV)**. Oba dolne okienka mają zniknąć z podglądu. Kliknij **Zastosuj** i wróć na plac. W kabinie dolne okienka mają zniknąć, a dolne szkła ciężarówki mają być bez obrazu z kamery. Główne lusterka i kamera cofania (`V`) mają działać. Przy błędzie zapisz zrzut i log.
6. **Zapis ustawienia lusterek.** Uruchom grę ponownie. Dolne okienka mają pozostać wyłączone. Włącz je, kliknij **Zastosuj** i sprawdź, czy oba dolne obrazy wróciły. Przy błędzie zapisz zrzuty ustawień i kabiny oraz log.
7. **Klakson.** Na placu naciśnij krótko, potem przytrzymaj `K`. Powtórz przyciskiem **Klakson** na ekranie jazdy (w razie potrzeby zmień kamerę klawiszem `C`). Puść mysz także poza przyciskiem. Oczekuj krótkiego sygnału po muśnięciu, ciągłego tonu przy trzymaniu i ciszy po wybrzmieniu. Po otwarciu i zamknięciu **Panel → Ustawienia** klakson ma milczeć do kolejnego naciśnięcia. Przy błędzie zapisz nagranie i log.
8. **Las w tym samym kadrze.** W pasku adresu rozpakowanego folderu wpisz `cmd`. Uruchom polecenia osobno, zamykając grę między próbami. Porównaj dalekie korony przy tej samej rozdzielczości. Dla tekstur koloru koron 4096 × 1024 oczekiwany limit to 2048 × 512 w High i 4096 × 1024 w Ultra. Potwierdź wymiar w audycie tekstur, jeśli go masz. Zapisz ustawienia i zużycie pamięci karty (VRAM). Przy błędzie dołącz oba zrzuty i logi.

   ```bat
   Kamion-okno.cmd -scene dk65-07 -qacam drive-kozince -lighting clear -tier High
   Kamion-okno.cmd -scene dk65-07 -qacam drive-kozince -lighting clear -tier Ultra
   ```

9. **Las w ruchu.** Powtórz oba starty bez `-qacam drive-kozince` i przejedź ten sam odcinek. Korony powinny wyglądać stabilnie. Przy przeskokach szczegółowości, migotaniu lub zacięciach zapisz miejsce, profil, nagranie i log.
10. **Wycieraczki i woda.** Na placu w kabinie przełączaj `U` (wyłączone → przerywane → 1 → 2 → wyłączone). Powtórz po starcie `Kamion-okno.cmd -scene DrivingLab -rq_wet 1`. Pióra mają zetrzeć krople wzdłuż ruchu, po czym krople mają wracać. Szuranie ma pasować do ruchu i brzmieć inaczej na mokro. Przy parkowaniu słychać stuk. Na biegu 2 nasłuchuj podwójnego uderzenia. Przy błędzie zapisz tryb, nagranie szyby z dźwiękiem i log.
11. **Hamowanie i naczepa.** Kilka razy lekko dohamuj z małej prędkości (`S` lub strzałka w dół) i przejedź z naczepą po nierównościach. Sporadyczny pisk ma być krótki. Grzechot ma towarzyszyć wstrząsom i być cichszy w kabinie. Uzupełnij odsłuch poniżej. Przy błędzie zapisz prędkość, nawierzchnię, kamerę, nagranie i log.
12. **Kadry odbiorowe.** Otwórz od lidera PNG High sprzed i po zmianach dla Tykocina, Knyszyna-W i Kozinców, osobno dla pogody `clear` i `overcast`. Porównaj most i kościół, brzeg kukurydzy oraz korony lasu. Zapisz `PASS` lub `FAIL` z nazwą kadru. Przy błędzie dołącz parę PNG, a dla problemu z jazdy też zrzut i log.

## Co posłuchać w #11

W czasie jazdy otwórz **Panel → Ustawienia**. W sekcji **Dźwięki** porównaj ustawienia **synteza** i **nagrania**. Przy problemie zapisz wybraną opcję, widok, miejsce i moment wystąpienia. Dołącz nagranie i log.

- Na postoju w syntezie posłuchaj sprężarki w kabinie i z kamery pościgowej. Sprawdź, czy głośność skacze co około 2 s. Utrzymaj około 800 obr./min pod lekkim obciążeniem i w obu zestawach nasłuchuj cyklicznego trzasku.
- Przy podobnej prędkości porównaj asfalt, beton i żwir. Szukaj pulsowania na betonie, zbyt cichego żwiru przy opcji **nagrania** i powtarzalnego szurania w kabinie. Przy zwalnianiu porównaj retarder i hamulec silnikowy w okolicy 1000 obr./min.
- W kabinie porównaj odgłos zwalniania hamulca roboczego i postojowego, oba dźwięki kierunkowskazu i dźwięk przełącznika. Jeśli jest dostępny przycisk **Drzwi: otwórz**, posłuchaj też drzwi. Zwróć uwagę, czy pisk przy lekkim hamowaniu wybija się ponad resztę.
- Porównaj suche i mokre wycieraczki z kroku 10. Słuchaj rytmu szurania i stuku przy parkowaniu.
- Włącz **Głos nawigacji GPS** w **Ustawienia → Dźwięk** i jedź trasą ze skrętami. Posłuchaj „Za sto metrów skręć w prawo” i „… w lewo” (`GPS_B02_01` / `GPS_B02_02`). Mowa ma być czytelna, bez ostrych szczytów. Silnik i otoczenie mają przycichnąć na czas zapowiedzi, a potem wrócić do poprzedniej głośności.
