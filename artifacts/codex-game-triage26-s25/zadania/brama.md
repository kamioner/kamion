# g26-brama-s25 · B-702 · Wskazać właściwą bramę po pomyleniu wjazdów

Fala 26 · M (WORKING_VALUE). Cel gracza — Po złym wjeździe znajdź właściwą bramę bez zmiany celu.
Start od 24702b62f lub potomka. Bez zależności od innych kart fali.
D102 · Jeden profil = jedna firma. PLN, stała cena paliwa z pliku, nowe oferty klienta po 3 opłaconych dostawach, raport o północy symulacji. Parametry z Gameplay/Resources/EconomySettings.json, bez stałych w kodzie.

## Zakres
Tylko odczyt — `game/Assets/_Project/Gameplay/CompanyDirectory.cs`, `game/Assets/_Project/Gameplay/UnloadGate.cs`.
Dodaj GateRedirect. Zestaw klucz celu z kluczem mijanej bramy (region, firma, brama). Zwróć stan i polską wskazówkę z nazwą firmy, ID właściwej bramy i jej punktem z katalogu dla nawigacji. Nie wybieraj po samej odległości. Opisz punkt podłączenia przez lidera, bez zmian widoku i bootstrapu.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/GateRedirect.cs`
- `game/Assets/_Project/Gameplay/GateRedirect.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave26B702Tests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave26B702Tests.cs.meta`

## Odbiór
Dwie bramy jednej firmy oraz ten sam ID bramy w innym regionie: wskazanie zawsze prowadzi do celu. Właściwy wjazd wycisza ostrzeżenie, nieznany cel daje brak danych. Błędny wjazd nie otwiera rozładunku.

Poczekaj na zwolnienie PHONE_RUN. Przed Unity zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g26-brama-s25`. Po udanym zajęciu uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`, dołącz XML. Jeden proces Unity na projekt. W finally zwolnij `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g26-brama-s25`. Dla zmian wizualnych wykonaj visual-qa przed i po (High, clear i overcast), obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-702 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, dane prób oznacz WORKING_VALUE. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g26-brama-s25/WYNIKI.md. Bez push i scalania.
