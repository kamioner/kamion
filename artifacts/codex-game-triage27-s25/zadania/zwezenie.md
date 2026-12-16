# g27-zwezenie-s25 · B-711 · Wykryć wzajemne oczekiwanie pojazdów przy zwężeniu

Fala 27 · M (WORKING_VALUE). Cel gracza — Rozpoznaj zakleszczenie przy mijaniu.
Start od da186130a lub potomka. Bez zależności od innych kart fali 26 i 27.
D103 · Tylko makieta testowa bez importu świata, pieszych i zaparkowanych aut.

## Zakres
Tylko odczyt — `game/Assets/_Project/Gameplay/Traffic/TrafficTick.cs`.
Zbuduj detektor cyklu ID czekający → blokujący z warunkiem braku postępu przez konfigurowalny czas. W próbie TrafficTick podaj żądania z obu końców jednopasmowego odcinka. Wyklucz pojazdy bez zamiaru jazdy. Wywołaj moduł z testu i opisz sposób integracji dla lidera.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/Wave27WaitCycle.cs`
- `game/Assets/_Project/Gameplay/Wave27WaitCycle.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave27B711Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave27B711Tests.cs.meta`

## Odbiór
Stały cykl daje jedno zgłoszenie z ID i czasem. Łańcuch za pojazdem oczekującym na zewnętrzne zwolnienie oraz krótkie ustąpienie nie alarmują. Postęp zeruje licznik. Zamiana kolejności rejestracji zachowuje wynik.

Poczekaj na zwolnienie PHONE_RUN. Zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g27-zwezenie-s25`. Po udanym zajęciu wykonaj `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`, dołącz XML. Jeden proces Unity na projekt. Dla zmian wizualnych wykonaj visual-qa przed i po (High, clear i overcast), obejrzyj PNG. W finally zwolnij slot `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g27-zwezenie-s25`.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-711 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, parametry prób oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g27-zwezenie-s25/WYNIKI.md. Bez push i scalania.
