# g20-ponowienia-s25 · B-504 · Uniknąć powtarzanych prób odczytu uszkodzonego odcinka

Fala 20 · S (WORKING_VALUE). Cel gracza — Uniknąć powtarzanych prób odczytu uszkodzonego odcinka.
Zależności S24 — zegar monotoniczny. Start niezależny na bazie po fali 19. Bez nowej decyzji właściciela.

## Zakres
Punkt odniesienia w repozytorium game/Assets/_Project/World/Runtime/Streaming/TileSceneSource.cs. Sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu. Dodaj samodzielną regułę oraz próbę EditMode na danych w pamięci. Podłączenie do gry zostaje u lidera.
Poza listą zapisu tylko odczyt. Bez zmian UI, ruchu AI i wspólnego bootstrapu.

Użyj sterowanego zegara i jawnego rozróżnienia błędu przejściowego od trwałego. Zbadaj także dwa żądania w tej samej chwili. Bez rzeczywistego oczekiwania.
Przeczytaj ADR 0235 i 0288. Użyj stabilnych ID i lokalnych danych próby. Bez zmian harmonogramu WorldStreamer.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/World/Runtime/Streaming/TileRetryGate.cs`
- `game/Assets/_Project/World/Runtime/Streaming/TileRetryGate.cs.meta`
- `game/Assets/_Project/Tests/EditMode/S24TileRetryGateTests.cs`
- `game/Assets/_Project/Tests/EditMode/S24TileRetryGateTests.cs.meta`

## Odbiór
Po błędzie odczytu zablokuj ponowienia tego samego ID do terminu z danych. Inny kafel przechodzi od razu. Po terminie dopuść jedną próbę, sukces zeruje licznik. Brak regionu w katalogu nie uruchamia ponowień.

Parametry prób oznacz WORKING_VALUE. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g20-ponowienia-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g20-ponowienia-s25`. Dołącz XML i ślad przypadku granicznego.
Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-504 w docs/owner/BACKLOG-S24.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g20-ponowienia-s25/WYNIKI.md. Bez push i scalania.
