# g26-dok-s25 · B-703 · Powtórzyć nieudane dokowanie bez ponownego przyjęcia ładunku

Fala 26 · M (WORKING_VALUE). Cel gracza — Popraw ustawienie naczepy bez utraty przyjętego ładunku.
Start od 24702b62f lub potomka. Bez zależności od innych kart fali.
D102 · Jeden profil = jedna firma. PLN, stała cena paliwa z pliku, nowe oferty klienta po 3 opłaconych dostawach, raport o północy symulacji. Parametry z Gameplay/Resources/EconomySettings.json, bez stałych w kodzie.

## Zakres
Tylko odczyt — `game/Assets/_Project/Gameplay/DockEnvelope.cs`, `game/Assets/_Project/Gameplay/UnloadGate.cs`, `game/Assets/_Project/Gameplay/DeliveryFlow.cs`.
Dodaj DockRetry. Połącz Fits i Evaluate z TryApply. Odróżnij odmowę przed DockReached od utraty warunków już w AtDock. Przy ponowieniu sprawdź geometrię, postój i hamulec od nowa, bez fikcyjnego Detached i bez wymuszania etapu. Opisz punkt podłączenia przez lidera, bez zmian widoku i bootstrapu.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/DockRetry.cs`
- `game/Assets/_Project/Gameplay/DockRetry.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave26B703Tests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave26B703Tests.cs.meta`

## Odbiór
Odtwórz zły kąt, korektę, odjazd przed potwierdzeniem i powrót. Udowodnij brak UnloadConfirmed przy niespełnionym warunku, zachowanie DeliveryId, jeden sukces i brak drugiego po ponowieniu.

Poczekaj na zwolnienie PHONE_RUN. Przed Unity zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g26-dok-s25`. Po udanym zajęciu uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`, dołącz XML. Jeden proces Unity na projekt. W finally zwolnij `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g26-dok-s25`. Dla zmian wizualnych wykonaj visual-qa przed i po (High, clear i overcast), obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-703 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, dane prób oznacz WORKING_VALUE. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g26-dok-s25/WYNIKI.md. Bez push i scalania.
