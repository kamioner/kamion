# g27-nazwy-s25 · B-721 · Sprawdzić kolejność długich nazw nadawcy i odbiorcy na wąskim panelu

Fala 27 · M (WORKING_VALUE). Cel gracza — Rozpoznaj nadawcę i odbiorcę przy długich nazwach.
Start od da186130a lub potomka. Bez zależności od innych kart fali 26 i 27.
D105 · Dyspozytornia domyślna i List przewozowy alternatywny. Wspólny model, istniejące tokeny, bez zmian rejestru i szablonów.

## Zakres
Tylko odczyt — `game/Assets/_Project/UI/Skins/SkinCatalog.cs`, `game/Assets/_Project/Gameplay/CompanyDirectory.cs`.
Zbuduj wąski panel próbny z osobnymi polami ról i wartości w obu skórkach. Użyj fikcyjnych nazw z polskimi znakami i wspólnym początkiem. Po układzie zmierz worldBound, kolejność i dostęp do pełnej treści.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave27B721Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave27B721Tests.cs.meta`

## Odbiór
Porównaj szeroki i wąski panel. Nadawca poprzedza odbiorcę, obszary nie nachodzą na siebie, pełne nazwy dostępne z klawiatury. Zamiana danych zmienia wartości bez zamiany etykiet. Dołącz wymiary i PNG.

Poczekaj na zwolnienie PHONE_RUN. Zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g27-nazwy-s25`. Po udanym zajęciu wykonaj `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`, dołącz XML. Jeden proces Unity na projekt. Wykonaj visual-qa przed i po (High, clear i overcast), obejrzyj PNG. W finally zwolnij slot `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g27-nazwy-s25`.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-721 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, parametry prób oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g27-nazwy-s25/WYNIKI.md. Bez push i scalania.
