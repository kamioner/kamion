# g27-skret-s25 · B-707 · Przepuścić zestaw kończący skręt przed ruszeniem kolumny

Fala 27 · M (WORKING_VALUE). Cel gracza — Rusz dopiero po przejściu ogona naczepy.
Start od da186130a lub potomka. Bez zależności od innych kart fali 26 i 27.
D103 · Tylko makieta testowa bez importu świata, pieszych i zaparkowanych aut.

## Zakres
Tylko odczyt — `game/Assets/_Project/Gameplay/Traffic/TrafficProfiles.cs`, `game/Assets/_Project/Gameplay/Traffic/TrafficTick.cs`.
Na makiecie skrętu wyznacz strefę konfliktu. Próbkuj obrys zestawu z TrafficProfiles i w Resolve zatrzymaj kolumnę aż cały obrys opuści strefę. Zapisz kroki wyjazdu ciągnika, naczepy i startu kolejki.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave27B707Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave27B707Tests.cs.meta`

## Odbiór
Gdy ciągnik jest już poza strefą, a tył nadal w niej, nikt nie rusza. Po zwolnieniu kolumna rusza w kolejności pasa. Powtórz dla lustrzanego skrętu i pustej strefy.

Poczekaj na zwolnienie PHONE_RUN. Zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g27-skret-s25`. Po udanym zajęciu wykonaj `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`, dołącz XML. Jeden proces Unity na projekt. Dla zmian wizualnych wykonaj visual-qa przed i po (High, clear i overcast), obejrzyj PNG. W finally zwolnij slot `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g27-skret-s25`.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-707 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, parametry prób oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g27-skret-s25/WYNIKI.md. Bez push i scalania.
