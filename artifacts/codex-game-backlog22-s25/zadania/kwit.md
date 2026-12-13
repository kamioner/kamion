# g15-kwit-s25 · B-305 · Kwit wypłaty

Fala 15 · S (WORKING_VALUE). Bez zależności od innych kart i bez decyzji właściciela. Cel gracza — odczytać kwotę za konkretny kurs również po restarcie.

## Zakres
Punkt odniesienia w repozytorium `game/Assets/_Project/Gameplay/DeliveryLedger.cs` (tylko odczyt).
Czytaj Snapshot. Nie dodawaj nowego formatu księgi ani wyliczeń ze zmiany salda.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/DeliveryReceipt.cs`
- `game/Assets/_Project/Gameplay/DeliveryReceipt.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave15DeliveryReceiptTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave15DeliveryReceiptTests.cs.meta`

## Odbiór
W pliku tymczasowym przyjmij dwa kursy tej samej definicji, opłać jeden. Po ponownym Read pokaż kwotę tylko dla opłaconego GUID. Oddziel wypłatę zerową od oczekującej i obcego ID. Odczyt nie zmienia pliku.

Użyj izolowanej próby EditMode. Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g15-kwit-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g15-kwit-s25`. Dołącz XML i przypadki graniczne.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-305 w docs/owner/BACKLOG-S22.md (jeśli brakuje, pobierz treść od lidera). Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g15-kwit-s25/WYNIKI.md. Bez push i scalania.
