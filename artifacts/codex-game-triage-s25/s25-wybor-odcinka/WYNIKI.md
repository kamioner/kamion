# B-216 · Pamięć wskazania odcinka

Poprawka działa w fixture. Odbiór integracyjny UNVERIFIED. Baza 48a16e20fd73b1d8ef07158a6e3c6cee156b8a2c, poprawka 3166b9aaa, scalenie lokalnego main 32d204004, próba końcowa ca0d30ac6.

## Wynik

W BootMenu.cs instancja menu przechowuje ID oglądanego odcinka dla każdej grupy. Pierwsze wejście wskazuje pierwszy wpis. Po zniknięciu ID wraca pierwszy uruchamialny, a przy braku startów pierwszy wpis. Zmiana kolejności wewnątrz grupy zachowuje wybór. Grupy pozostają w stałej kolejności na czas życia menu. Nowy Boot nadal czyta ostatni uruchomiony start z menu.region. Przeglądanie nie zapisuje preferencji.

W próbie A1–A3 i B1–B3 po obejrzeniu A3 i B3 powroty dawały A1/B1, teraz A3/B3. Z zawijaniem łącznie 2 → 0 dodatkowych ruchów. baza.log oraz przed-po-dotnet.log (58 asercji).

## Testy i dowody

- RegionSelectTests.cs, EditMode 24/25. Przeszły zmiana kolejności, zniknięcie wpisu i CaptureBootKeyboardAndPad. Istniejący ShippedCatalog_D67Full_IsEveryCatalogRegion wykazał 54 w d67-full przy 81 w katalogu, również przed scaleniem. Nie zmieniano asercji ani danych. EditMode-run.log i EditMode-xml.log.
- StartMenuFlowTests.cs, PlayMode 8/9. Przeszły powroty, zawijanie, grupa jednoelementowa, blokady przejazdu i braku instalacji oraz pamięć startu. Smoke Boot → DrivingLab → Boot przerwany w VehicleBody.Initialize (VehicleBody.cs:92, DrivingLabBootstrap.cs:124). PlayMode-run.log i PlayMode-xml.log.
- Cztery bramki GIS 77/77, budzety.log.
- Obejrzano 8 PNG boot-68-* i boot-81-* (960×540). Powrót DW669 Starosielce → S8-07 pokazuje węzeł Rzędziany 2/10. DW678-01 przy 68 niedostępny, przy 81 można wystartować. Wirtualna klawiatura i pad, stan kontrolek przekazany bezpośrednio do zdarzeń uGUI z uwagi na brak fokusu w batchmode. Fizyczne urządzenia i pełna ścieżka modułu wejścia playera UNVERIFIED. Aby powtórzyć, ustawić KAMION_B216_CAPTURE na bezwzględną ścieżkę katalogu dowodów.
- Boot High 1920×1080 boot-eye-level clear i overcast, boot-przed-* i boot-po-*. Cztery identyczne PNG (SHA256 26C049C3D186B45EE01F670C442C1C2785BDCC594D57037269737E74187E756F). Widać szachownicę, bryły i cienie. Kamera nie pokazuje jazdy. DrivingLab przed zmianą w obu pogodach zgłosił brak Tractor4x2_TRAKT i wyjątek PlaceVehiclesForPreview (drivinglab-przed-diagnoza.log). Brak zaimportowanego świata w worktree. Bez regeneracji, zmian prefabów i danych.

## Lider

Uzgodnić zakres d67-full z generatorem katalogu. Na projekcie z kompletem prefabów ponowić obie klasy i smoke, wykonać High clear/overcast przed i po z identycznego startu jazdy, sprawdzić klawiaturę i pad w playerze. Brak delty kafli.
