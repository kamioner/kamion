# B-222 · Czy usunięty cel wraca po restarcie?

**Win64 UNVERIFIED.** Wykonano 0 z 6 prób podstawowych. Brak pomiaru celu i prowadzenia przed zamknięciem oraz po restarcie. Nie ma podstaw do PASS ani FAIL. Nie uruchamiano Unity ani nie zmieniano profilu Windows.

Gałąź codex-g3-anulowanie-gps-s25, stan wejściowy d1473aa3dabcb0f4f5885b72b559be119838ad41, baza przeglądu 6da433c56. Kod paczki #12 sprawdzono przez git show dla c4ba86cd503d56714b0a32bb89a932fdbe97298d. W dozwolonym worktree polecenie poniżej nie zwróciło plików (kod 1). Brak też prefabu do odtworzenia buildu. VQA UNVERIFIED, bez zmian obrazu.

~~~powershell
rg --files --hidden --no-ignore -g Kamion.exe -g build.json -g Tractor4x2_TRAKT.prefab -g '*c4ba86*.zip' .
~~~

## Dowody z kodu #12

Ścieżki względem game/Assets/_Project. Zgodne z JAK-GRAC-PC §5.1 i ADR 0302 „Wybór celu”. Porównanie z d1473aa3d nie wykazało zmian NavigationService. Różnica w NavStreamFollower dotyczy dostępności kafli przewozu.

- UI/Navigation/FullMapView.cs:300–302,382,395 prowadzi z obu przycisków do ClearRoute. UI/Navigation/NavigationService.cs:413,445–454 zapisuje udany cel lokalny jako nav.dest.<region> z jawnym Save. Wiersze 432–443 zerują pinezkę i prowadzenie w pamięci, po czym wykonują DeleteKey bez jawnego Save.
- NavigationService.cs:494,515–524 zapisuje wybór korytarza, a przy EndTrip(true) zapisuje nav.trip=- przed DeleteKey. Zapis wyłącza automatyczny korytarz, ale nie obejmuje późniejszego usunięcia pinezki.
- Gameplay/NavStreamFollower.cs:122–145,236 i NavigationService.cs:141 oraz warunek m_RestoreAt wskazują, że aktywna podróż może zasłonić lokalny cel. Odtworzenie pinezki wymaga pozycji i braku podróży po odliczeniu 0,5 s. Późniejszy Save może utrwalić usunięcie. Sam kod nie rozstrzyga stanu po przerwaniu.

## Próby do wykonania przez lidera

Na odizolowanym profilu Windows użyć playera #12, tego samego regionu i miejsca startu, ze streamingiem, bez -route_to i bez przewozu. Włączyć -nav_log 1 (proponowany odstęp 1 s, WORKING_VALUE). Dla lokalnej próby ustawić najpierw brak korytarza, następnie zaplanować osiągalną pinezkę. Dla korytarza wybrać z mapy dostępny cel inny niż domyślny. Przed każdą próbą anulowania potwierdzić trwałość celu przez restart kontrolny.

| Cel | Czynność i zakończenie | Oczekiwany cel / prowadzenie po starcie | Pomiar przed / po |
|---|---|---|---|
| Pinezka | Zachować, zwykłe | Ta sama pinezka / aktywne | UNVERIFIED / UNVERIFIED |
| Pinezka | Wyczyścić, zwykłe | Brak / brak | UNVERIFIED / UNVERIFIED |
| Pinezka | Wyczyścić, przerwać | Brak / brak | UNVERIFIED / UNVERIFIED |
| Korytarz | Zachować, zwykłe | To samo ID / aktywne | UNVERIFIED / UNVERIFIED |
| Korytarz | Wyczyścić, zwykłe | Brak / brak | UNVERIFIED / UNVERIFIED |
| Korytarz | Wyczyścić, przerwać | Brak / brak | UNVERIFIED / UNVERIFIED |

Na pełnej mapie użyć „Wyczyść” lub „Wyczyść trasę”. Sam wybór braku celu pomija DeleteKey. Potwierdzić zniknięcie celu i linii, po czym zamknąć normalnie albo natychmiast przerwać wyłącznie własny PID bez zmiany ustawień. Zachować zrzuty mapy i osobne logi przed i po. Po uzyskaniu pozycji i zakończeniu planowania porównać pinezkę oraz pola trip, route, onRoute, remaining z [NAV] status. Samo onRoute=false nie oznacza braku prowadzenia.

Dodatkowo powtórzyć przerwanie korytarza po uprzednim zapisaniu pinezki w tym samym regionie. Powrót celu po anulowaniu oznacza FAIL nawet bez prowadzenia. Jeśli wróci pinezka, sprawdzić utrwalenie DeleteKey na końcu ClearRoute (wiersz 442). Jeśli wróci ID, sprawdzić EndTrip i ChooseTrip. Brak odtworzenia kontroli unieważnia próbę. Powtórzyć po integracji B-221.

## Budżety GIS

PASS, 77/77 w 63,94 s, kod wyjścia 0. Bez zmian źródeł i danych.

~~~powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~
