# g16-wyplata-s25 · B-319 · Oddanie przy rampie

Fala 16 · L (WORKING_VALUE). Cel gracza — Dokończyć manewr i odebrać wynagrodzenie.
Zależności S22 — B-303, B-304, B-305, B-318. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkty odniesienia w game/Assets/_Project — `Gameplay/DrivingLabBootstrap.cs`, `Gameplay/DeliveryLedger.cs`. Poza listą zapisu tylko odczyt.
Połącz stan B-318 z DockEnvelope, UnloadGate i DeliveryReceipt. Wywołaj ConfirmUnload po zgodzie bramki. Zwróć kwit z GUID, klientem i czasem symulacji. Udostępnij punkt przerwania między wypłatą a zwolnieniem ładunku.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/RampSettlement.cs`
- `game/Assets/_Project/Gameplay/RampSettlement.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave16RampSettlementTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave16RampSettlementTests.cs.meta`

## Odbiór
Na placu przejedź przez cel, potem zaparkuj i potwierdź dwa razy. Tylko druga faza daje wypłatę, przyrost salda równy jednej kwocie testowej i zwolnienie ładunku.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g16-wyplata-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g16-wyplata-s25`. Dołącz XML i przypadki graniczne. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-319 w docs/owner/BACKLOG-S22.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ustawień projektu, pakietów, asmdef, wspólnych scen i prefabów oraz kasowania meta. Generuj próby kodem. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g16-wyplata-s25/WYNIKI.md. Bez push i scalania.
