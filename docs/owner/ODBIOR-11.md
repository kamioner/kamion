# Odbiór wersji testowej nr 11 na PC

[Co nowego w wersji nr 11](CO-NOWEGO-11.md)

Przy każdym kroku zapisz `OK` albo `BŁĄD`. Jeśli wystąpi błąd, opisz objaw i uruchom `Zbierz-logi.cmd` przed kolejnym startem gry. Klawisze podano dla domyślnych przypisań. [Jak zebrać logi i zrzuty](JAK-GRAC-PC.md#5-logi-dane-i-zrzuty)

1. **Rozpakowanie i uruchomienie.** Rozpakuj paczkę i uruchom `Kamion-okno.cmd`. Zapisz konfigurację komputera, wersję sterownika karty graficznej oraz `gitSha` i `contentHash` z `build-id.json`. W **Informacje → OpenStreetMap** ma być dopisek o bazie nawigacji **ODbL 1.0**. Archiwum `kamion-nav-odbl.zip` powinno znajdować się obok `Kamion.exe` i otwierać się bez błędu. Przy błędzie zapisz zrzut ekranu lub folderu i log z uruchomienia gry.
2. **Przypisania w menu startowym.** Otwórz **Ustawienia → Sterowanie → Przypisania klawiszy i pada…**. Szukaj nazw „Spacja” i „Strzałka w górę”. Przypisz akcji wolny klawisz, a jeśli masz pad, zmień też przycisk przypisany do jednej akcji na stronie **Pad**. Zmiany mają pojawić się od razu. Przy błędzie zapisz zrzut, akcję i użyty klawisz lub przycisk.
3. **Zapis przypisań.** Zamknij grę i uruchom ją ponownie. Zmiany mają być widoczne w panelu i działać na **Plac testowy**. Przywróć poprzednie przypisania. Przy błędzie dołącz zrzut panelu i log jazdy.
4. **Lusterka przy wysokiej jakości grafiki.** W menu wybierz **Ustawienia → Grafika → Jakość grafiki → wysoka** i **Zastosuj**. W zakładce **Lusterka** opcja **Dolne okienka (klasa IV)** ma być włączona w nowym profilu. Na placu przełącz kamerę na widok z kabiny (`C`) i włącz okienka (`L`), jeśli są wyłączone. Sprawdź obraz w obu głównych i obu dolnych okienkach. Przy błędzie zapisz zrzuty ustawień i kabiny oraz log.
5. **Wyłączenie dolnych okienek.** Wróć do menu startowego (`Esc`). W **Ustawienia → Lusterka** wyłącz **Dolne okienka (klasa IV)**. Oba dolne okienka mają zniknąć z podglądu. Kliknij **Zastosuj** i wróć na plac. W kabinie dolne okienka mają zniknąć, a dolne lusterka na ciężarówce nie powinny pokazywać obrazu z kamery. Główne lusterka i kamera cofania (`V`) mają działać. Przy błędzie zapisz zrzut i log.
6. **Zapis ustawienia lusterek.** Uruchom grę ponownie. Dolne okienka mają pozostać wyłączone. Włącz je, kliknij **Zastosuj** i sprawdź, czy oba dolne obrazy wróciły. Przy błędzie zapisz zrzuty ustawień i kabiny oraz log.
7. **Klakson.** Na placu krótko naciśnij klawisz `K`, a następnie go przytrzymaj. Powtórz przyciskiem **Klakson** na ekranie jazdy (w razie potrzeby zmień kamerę klawiszem `C`). Sprawdź też, co się dzieje, gdy zwolnisz przycisk myszy po przesunięciu kursora poza przycisk **Klakson**. Krótkie naciśnięcie powinno dać krótki sygnał, a przytrzymanie ciągły ton. Po zwolnieniu przycisku sygnał powinien wybrzmieć i zamilknąć. Po otwarciu i zamknięciu **Panel → Ustawienia** klakson ma milczeć do kolejnego naciśnięcia. Przy błędzie zapisz nagranie i log.
8. **Las w tym samym kadrze.** W pasku adresu rozpakowanego folderu wpisz `cmd`. Uruchom polecenia osobno, zamykając grę między próbami. Porównaj dalekie korony przy tej samej rozdzielczości. Jeśli masz raport z kontroli tekstur, sprawdź w nim rozdzielczość obrazów określających kolor koron drzew. Dla źródłowej tekstury 4096 × 1024 limit wynosi 2048 × 512 przy jakości **wysoka** i 4096 × 1024 przy jakości **ultra**. Zapisz ustawienia i zużycie pamięci karty (VRAM). Przy błędzie dołącz oba zrzuty i logi.

   ```bat
   Kamion-okno.cmd -scene dk65-07 -qacam drive-kozince -lighting clear -tier High
   Kamion-okno.cmd -scene dk65-07 -qacam drive-kozince -lighting clear -tier Ultra
   ```

9. **Las w ruchu.** Ponownie uruchom grę w obu ustawieniach bez `-qacam drive-kozince` i przejedź ten sam odcinek. Korony powinny wyglądać stabilnie. Jeśli szczegółowość koron zmienia się skokowo albo pojawia się migotanie lub zacięcia, zapisz miejsce, profil, nagranie i log.
10. **Wycieraczki i woda.** Na placu przełączaj tryb wycieraczek klawiszem `U` w widoku z kabiny (wyłączone → przerywane → 1 → 2 → wyłączone). Powtórz po starcie `Kamion-okno.cmd -scene DrivingLab -rq_wet 1`. Krople powinny znikać pod przesuwającymi się piórami i stopniowo pojawiać się ponownie. Szuranie ma pasować do ruchu i brzmieć inaczej na mokrej szybie. Gdy pióra wracają do położenia spoczynkowego, powinno być słychać stuk. W trybie 2 nasłuchuj podwójnego uderzenia. Przy błędzie zapisz tryb, nagranie szyby z dźwiękiem i log.
11. **Hamowanie i naczepa.** Kilka razy lekko zahamuj przy małej prędkości (`S` lub strzałka w dół) i przejedź z naczepą po nierównościach. Sporadyczny pisk ma być krótki. Grzechot ma towarzyszyć wstrząsom i być cichszy w kabinie. Uzupełnij odsłuch poniżej. Przy błędzie zapisz prędkość, nawierzchnię, kamerę, nagranie i log.
12. **Kadry odbiorowe.** Otwórz otrzymane od lidera zrzuty PNG sprzed i po zmianach. Sprawdź Tykocin, Knyszyn-W i Kozince przy wysokiej jakości grafiki, osobno przy bezchmurnej pogodzie (`clear`) i przy zachmurzeniu (`overcast`). Porównaj most i kościół, brzeg kukurydzy oraz korony lasu. Zapisz `PASS` lub `FAIL` z nazwą kadru. Przy błędzie dołącz parę PNG, a dla problemu z jazdy też zrzut i log.

## Co sprawdzić w dźwięku wersji nr 11

W czasie jazdy otwórz **Panel → Ustawienia**. W sekcji **DŹWIĘK** odszukaj ustawienie **Dźwięki** i porównaj opcje **synteza** i **nagrania**. Przy problemie zapisz wybraną opcję, widok, miejsce i moment wystąpienia. Dołącz nagranie i log.

- Na postoju wybierz **synteza** i posłuchaj sprężarki w widoku z kabiny oraz zza ciężarówki. Sprawdź, czy głośność skacze co około 2 s. Utrzymaj około 800 obr./min pod lekkim obciążeniem i w obu ustawieniach dźwięku nasłuchuj cyklicznego trzasku.
- Przy podobnej prędkości porównaj asfalt, beton i żwir. Szukaj pulsowania na betonie, zbyt cichego żwiru przy opcji **nagrania** i powtarzalnego szurania w kabinie. Przy zwalnianiu porównaj dźwięk zwalniacza i hamulca silnikowego w okolicy 1000 obr./min.
- W kabinie porównaj odgłos zwalniania hamulca roboczego i postojowego, oba dźwięki kierunkowskazu i dźwięk przełącznika. Jeśli jest dostępny przycisk **Drzwi: otwórz**, posłuchaj też drzwi. Zwróć uwagę, czy pisk przy lekkim hamowaniu wybija się ponad resztę.
- Porównaj pracę wycieraczek na suchej i mokrej szybie z kroku 10. Słuchaj rytmu szurania i stuku przy powrocie piór do położenia spoczynkowego.
- W menu startowym włącz **Ustawienia → Dźwięk → Głos nawigacji GPS** i jedź trasą ze skrętami. Posłuchaj „Za sto metrów skręć w prawo” i „… w lewo” (`GPS_B02_01` / `GPS_B02_02`). Mowa ma być czytelna, bez nagłych skoków głośności. Silnik i otoczenie mają przycichnąć na czas zapowiedzi, a potem wrócić do poprzedniej głośności.
