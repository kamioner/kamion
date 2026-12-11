# Status B-142

- Baza `bdc76a220c6270f2b9350eff128a2486370025db` = lokalny main na starcie. Przejrzano ADR 0020, 0082 i 0261. Pula heavy 5/5, przygotowanie pomiaru offline na kodzie źródłowym.
- Następna komenda odbiorowa: `pwsh scripts/unity-slot.ps1 -Status -Pool heavy`.
- Próba offline na rzeczywistym solverze i CabDisplaySource z bazy: 90 km/h, factor=0, bieg 12, sprzęgło=1, LastLoad=0 → 2,4 l/h i 0,040000 l/60 s. Szczegóły w `offline-before.log`.
- Następna komenda pomiarowa po zmianie: `dotnet run --project "$env:TEMP/kamion-B142-offline/B142.csproj" -- game/Assets/_Project/Vehicle/Physics/Definitions/Data after`.
- Zmiana i regresja w wejściu licznika. Próba offline po zmianie: pełne odcięcie 0 l/h i 0 l/60 s. Pozostałe wartości i stan solvera w sześciu próbach zgodne z bazą. Formuła BSFC pozostaje wspólna dla zasilanych stanów.
- Następna komenda pod slotem heavy: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter TurnSignalAndInstrumentTests`.
- Cztery bramki GIS przez `wgpy.cmd` i slot heavy: 77 passed w 197,09 s (exit 0). Unity rozpoczął próbę bazową w Win64.
- Następna komenda pod slotem heavy: `pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Pc -BuildTarget Win64 -Tier High -Lighting clear -Cameras cab-dash -Width 960 -Height 540 -OutputDir artifacts/codex-game-triage-s25/s25-paliwo-na-limiterze/vqa-before-clear`.
- Wstępny raport zawiera wyniki pomiaru offline i komplet bramek GIS. Unity importuje zależności dla pierwszego przebiegu Win64.
- Po imporcie skrypt wykona `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter TurnSignalAndInstrumentTests` na obu wersjach.
- Bazowy Unity EditMode potwierdził reprodukcję. 25/26 przeszło, jedyna porażka to pełne odcięcie z naliczaniem 2,4 l/h. Poprawiono odczyt wyjścia NUnit w tymczasowej otoczce.
- Następna komenda pod slotem heavy to `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter TurnSignalAndInstrumentTests` na zmianie, po dwóch kadrach bazowych.
- Bazowe Visual QA High clear i overcast, cab-dash 960×540, zakończyło się FAIL przed renderem. DrivingLab nie ma prefabu Tractor4x2_TRAKT, a przygotowanie kadru kończy się NullReferenceException.
- Następna komenda pod slotem heavy to powtórzenie `pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Pc -BuildTarget Win64 -Tier High -Lighting overcast -Cameras cab-dash -Width 960 -Height 540 -OutputDir artifacts/codex-game-triage-s25/s25-paliwo-na-limiterze/vqa-after-overcast` po EditMode zmiany.
- Unity EditMode po zmianie przeszedł 26/26. Pełne odcięcie 0 l/h i 0 l/60 s. Sześć pozostałych scenariuszy ma takie same wartości jak baza. W szczególności odjęcie gazu przy factor=1 daje 2,4 l/h.
- Następna komenda próby panelu na testowym podwoziu to `pwsh -NoProfile -File "$env:TEMP/kamion-B142-smoke-foreground.ps1"` po zakończeniu Visual QA.
- Oba przebiegi Visual QA po zmianie zakończyły się przed renderem z tym samym brakującym prefabem. Cztery próby bez PNG z kabiny. Slot zwolniono, próbę panelu zakolejkowano.
- Następna komenda pod slotem heavy to `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter LimiterCabScreenSmoke` z tymczasową próbą panelu i telemetrii.
