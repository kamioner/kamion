# g27-wjazd-s25 · B-709 · Sprawdzić reakcję kolejki na zatrzymanie gracza w połowie wjazdu

Fala 27 · M (WORKING_VALUE). Cel gracza — Zatrzymaj zestaw w połowie wjazdu bez najechania od tyłu.
Start od da186130a lub potomka. Bez zależności od innych kart fali 26 i 27.
D103 · Tylko makieta testowa bez importu świata, pieszych i zaparkowanych aut.

## Zakres
Tylko odczyt — `game/Assets/_Project/Gameplay/Traffic/TrafficColumn.cs`, `game/Assets/_Project/Gameplay/Traffic/TrafficBody.cs`.
W lokalnej scenie fizyki ustaw gracza jako prowadzącego i kolejkę na wspólnej osi. Porównaj przejazd ciągły z postojem w poprzek granicy wjazdu. Rejestruj LeaderId, Gap, prędkość i kontakty na każdym kroku.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave27B709Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave27B709Tests.cs.meta`

## Odbiór
Przy takim samym bezpiecznym odstępie początkowym kolejka hamuje bez kontaktu i wyprzedzania. Po ruszeniu gracza każdy kolejny pojazd odzyskuje postęp. Podaj minimalną lukę w m i czas reakcji w s.

Poczekaj na zwolnienie PHONE_RUN. Zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g27-wjazd-s25`. Po udanym zajęciu wykonaj `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`, dołącz XML. Jeden proces Unity na projekt. Dla zmian wizualnych wykonaj visual-qa przed i po (High, clear i overcast), obejrzyj PNG. W finally zwolnij slot `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g27-wjazd-s25`.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-709 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, parametry prób oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g27-wjazd-s25/WYNIKI.md. Bez push i scalania.
