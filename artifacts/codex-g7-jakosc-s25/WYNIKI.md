# B-225 | codex-g7-jakosc-s25
Poprawka da0eb7d68. Odbiór offline PASS. Player i VQA UNVERIFIED.

Próba .NET na bazie codex-b225-s25, dostosowana do Commit z jednym argumentem. Produkcyjny zapis w oddzielnych katalogach, wyciąg Awake, symulowane Unity, PlayerPrefs i sprzęt. Odczyt actual pochodzi z QualityTiers.Current, model_tier z PcSettingsRuntime.Current, saved_tier z preferencji. Dane sprzętowe WORKING_VALUE.

Przed zmianą powrót do Boot zachował High. Zapis samego HUD 1 → 1,1 przy zapisanym Low przywrócił Low. Próba zatrzymała się na pierwszym błędzie D74-1660 (przed.txt).
Po zmianie PcSettingsRuntime.cs pomija ponowne zastosowanie niezmienionej preferencji przy aktywnej fladze. Ręczna zmiana jakości pozostaje możliwa. PcAutoTierTests.cs dodaje 5 przypadków decyzji o zastosowaniu tieru.

Po zmianie 90/90 (macierz.csv, po.txt). Auto 4 High, 4 Medium, 2 Low. Na 10 profilach zapis Low → start Low → -tier High → powrót High → zapis HUD High → restart bez flagi Low. Model i preferencja podczas wymuszenia pozostają Low. Cztery zestawy GIS 77/77 (budzety.txt). Powtórzenie z katalogu worktree przez pwsh artifacts/codex-g7-jakosc-s25/proba.ps1.

Brak Kamion.exe i Tractor4x2_TRAKT.prefab w worktree. Bez Unity, EditMode, zrzutu ustawień i PNG High clear/overcast przed i po. Próba nie ładuje sceny jazdy ani URP.
Lider po zbudowaniu wersji z poprawką na osobnym koncie Windows powinien uruchomić auto, zapisać Low, zamknąć grę, uruchomić z -tier High, wejść do jazdy, wrócić, zapisać tylko HUD i ponownie wejść do jazdy. Porównać [BOOT], [PC_TIER] i [CONTROLS] menu-start z ekranem ustawień i zapisem. Po restarcie bez flagi potwierdzić Low. Zachować logi i PNG obu wariantów pogody.
