# g27-wznowienie-s25 · B-726 · Wstrzymać jazdę po odłączeniu kierownicy i potwierdzić wznowienie

Fala 27 · M (WORKING_VALUE). Cel gracza — Po utracie kierownicy wznów jazdę świadomie.
Start od da186130a lub potomka. Bez zależności od innych kart fali 26 i 27.
PC · Syntetyczne wejście bez sprzętu. Wynik sprzętowy UNVERIFIED.

## Zakres
Tylko odczyt — `game/Assets/_Project/Input/HidWheelDriverInput.cs`, `game/Assets/_Project/Input/PcWheel.cs`, `game/Assets/_Project/Input/DriverIntent.cs`.
Dodaj automat dla sygnału Connected aktywnej kierownicy. Przy utracie połączenia zażądaj pauzy, wyzeruj intencję jazdy i wywołaj przekazany callback zatrzymania FFB zgodny z PcWheel.Stop. Oddziel powrót urządzenia od potwierdzenia gracza. Wywołaj moduł z testu i opisz sposób integracji dla lidera.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Input/Wave27ReconnectGate.cs`
- `game/Assets/_Project/Input/Wave27ReconnectGate.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave27B726Tests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave27B726Tests.cs.meta`

## Odbiór
Zapisz sekwencję stanów i wywołań. Odłączenie daje jedną pauzę. Potwierdzenie przed powrotem urządzenia nie działa. Samo podłączenie nie wznawia jazdy. Sprawdź drugie odłączenie, cudzą pauzę i jazdę klawiaturą.

Poczekaj na zwolnienie PHONE_RUN. Zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g27-wznowienie-s25`. Po udanym zajęciu wykonaj `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`, dołącz XML. Jeden proces Unity na projekt. Dla zmian wizualnych wykonaj visual-qa przed i po (High, clear i overcast), obejrzyj PNG. W finally zwolnij slot `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g27-wznowienie-s25`.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-726 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, parametry prób oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g27-wznowienie-s25/WYNIKI.md. Bez push i scalania.
