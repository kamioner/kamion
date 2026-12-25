# ADR DRAFT — menu główne gracza i menu twórców

Status: propozycja działu interfejs, 26.12.2026. Powiązane: ADR 0229, 0265, 0277, 0283, D105.

## Decyzja
1. Pierwszym ekranem jest `MainMenuScreen` (UI Toolkit, szablon `Skins/<skórka>/MainMenu/menu`). Reguły są w czystej klasie `MainMenuModel`.
2. `BootMenu` zostaje bez zmian jako menu twórców: F9 lub `-creator_menu 1`. `GameBootstrap.Menu` jest `null`, dopóki nie jest otwarte.
3. W menu nie ma sesji jazdy, więc firmę wolno zmienić także przy otwartym kursie (`CompanyFiles`). W scenie jazdy nadal obowiązuje blokada `CompanyProfile.Store`.
4. Start z menu nie podaje dystansu trasy (`route_s` = -1), więc zestaw staje na placu odbioru, jeśli region go ma, a inaczej w zwykłym punkcie startu.
5. Identyfikatory zamienia na nazwy `PlaceNames`. Nieznany identyfikator daje „Podlasie”, nigdy surowy tekst.
6. Dane karty kursu (długość, czas, linia) liczy planer GPS w teście `tools/nav-runner` i zapisuje do pliku, żeby gra nie planowała trasy dla podglądu.

## Skutki
Nowy kafel wymaga wpisu w `place_names.authored.json`, a nowy lub zmieniony kurs odświeżenia `course_previews.json`. Pilnują tego testy offline.
