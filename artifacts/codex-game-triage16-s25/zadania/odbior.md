# g16-odbior-s25 · B-317 · Odbiór na placu

Fala 16 · L (WORKING_VALUE). Cel gracza — Podjechać ciągnikiem pod wyznaczoną firankę i ruszyć z nią.
Zależności S22 — B-302, B-316. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkty odniesienia w game/Assets/_Project — `Gameplay/DrivingLabBootstrap.cs`, `Vehicle/Runtime/TrailerBody.cs`. Poza listą zapisu tylko odczyt.
Na placu podłącz wynik B-316 do TrailerMatch i DeliveryFlow. Obserwuj realny stan siodła w stałym kroku. Sprawdź również sprzęg z obcą naczepą. Udostępnij zmianę gotowości wraz z GUID.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/TrailerPickup.cs`
- `game/Assets/_Project/Gameplay/TrailerPickup.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave16TrailerPickupTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave16TrailerPickupTests.cs.meta`
- `game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs`

## Odbiór
Na placu podjedź poza tolerancją siodła, następnie w osi. Dopiero fizyczne sprzęgnięcie właściwego egzemplarza przełącza kurs na dojazd. Rozpięcie cofa etap.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g16-odbior-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g16-odbior-s25`. Dołącz XML i przypadki graniczne. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-317 w docs/owner/BACKLOG-S22.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ustawień projektu, pakietów, asmdef, wspólnych scen i prefabów oraz kasowania meta. Generuj próby kodem. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g16-odbior-s25/WYNIKI.md. Bez push i scalania.
