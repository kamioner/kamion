# g16-oferta-s25 · B-316 · Przyjęcie przewozu

Fala 16 · M (WORKING_VALUE). Cel gracza — Zarezerwować kurs z mapy bez podwójnego wpisu.
Zależności S22 — B-301. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkty odniesienia w game/Assets/_Project — `Gameplay/NavStreamFollower.cs`, `Gameplay/DeliveryLedger.cs`. Poza listą zapisu tylko odczyt.
Połącz potwierdzenie mapy w NavStreamFollower z DeliveryLedger.Accept i DeliveryFlow. Zablokuj ponowienie dla tej samej próby, pozwól później przyjąć nowy kurs tej samej definicji. Przekaż GUID, ID naczepy i cargoPreset.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/OfferAcceptance.cs`
- `game/Assets/_Project/Gameplay/OfferAcceptance.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave16OfferAcceptanceTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave16OfferAcceptanceTests.cs.meta`
- `game/Assets/_Project/Gameplay/NavStreamFollower.cs`

## Odbiór
Potwierdź dwukrotnie tę samą ofertę przed odświeżeniem UI. Jest jeden GUID w księdze i w aktywnym kursie. Wycofanie przed potwierdzeniem nie tworzy wpisu.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g16-oferta-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g16-oferta-s25`. Dołącz XML i przypadki graniczne. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-316 w docs/owner/BACKLOG-S22.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ustawień projektu, pakietów, asmdef, wspólnych scen i prefabów oraz kasowania meta. Generuj próby kodem. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g16-oferta-s25/WYNIKI.md. Bez push i scalania.
