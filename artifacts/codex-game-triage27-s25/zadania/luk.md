# g27-luk-s25 · B-710 · Porównać odstęp za naczepą na łuku i na prostej

Fala 27 · M (WORKING_VALUE). Cel gracza — Zachowaj odstęp za naczepą również na zakręcie.
Start od da186130a lub potomka. Bez zależności od innych kart fali 26 i 27.
D103 · Tylko makieta testowa bez importu świata, pieszych i zaparkowanych aut.

## Zakres
Tylko odczyt — `game/Assets/_Project/Gameplay/Traffic/TrafficProfiles.cs`, `game/Assets/_Project/Gameplay/Traffic/TrafficColumn.cs`, `game/Assets/_Project/Gameplay/Traffic/TrafficBody.cs`.
Dla tej samej prędkości i separacji po osi porównaj prostą oraz łuki obu znaków. Obok Gap oblicz niezależnie odległość obrysów naczepy i przodu auta oraz lukę po osi z projekcji narożników.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave27B710Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave27B710Tests.cs.meta`

## Odbiór
Raportuj minima w m i różnice względem prostej. Nie wymagaj równości łuku z cięciwą. Kontrola z celowym przecięciem wykrywa kolizję, próba bezpieczna jej nie zgłasza.

Poczekaj na zwolnienie PHONE_RUN. Zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g27-luk-s25`. Po udanym zajęciu wykonaj `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`, dołącz XML. Jeden proces Unity na projekt. Dla zmian wizualnych wykonaj visual-qa przed i po (High, clear i overcast), obejrzyj PNG. W finally zwolnij slot `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g27-luk-s25`.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-710 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, parametry prób oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g27-luk-s25/WYNIKI.md. Bez push i scalania.
