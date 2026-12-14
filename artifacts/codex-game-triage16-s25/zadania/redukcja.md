# g16-redukcja-s25 · B-326 · Powód odmowy biegu

Fala 16 · M (WORKING_VALUE). Cel gracza — Zrozumieć, dlaczego skrzynia nie przyjęła redukcji.
Zależności S22 — —. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkty odniesienia w game/Assets/_Project — `Vehicle/Physics/Components/AmtController.cs`, `UI/CabDisplays/CabDisplayState.cs`. Poza listą zapisu tylko odczyt.
Przekaż przyczynę z AmtController do CabDisplayState przez istniejący kierunek zależności. Sprawdź też brak nowego żądania i porównaj przełożenia przed i po zmianie kodu.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/ShiftFeedback.cs`
- `game/Assets/_Project/Gameplay/ShiftFeedback.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave16ShiftFeedbackTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave16ShiftFeedbackTests.cs.meta`
- `game/Assets/_Project/Vehicle/Physics/Components/AmtController.cs`
- `game/Assets/_Project/UI/CabDisplays/CabDisplayState.cs`

## Odbiór
Wymuś redukcję grożącą nadmiernymi obrotami i dozwoloną redukcję. Pierwsza zwraca przyczynę przy wzroście RejectedShiftCount, druga czyści komunikat. Zachowaj przełożenia.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g16-redukcja-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g16-redukcja-s25`. Dołącz XML i przypadki graniczne. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-326 w docs/owner/BACKLOG-S22.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ustawień projektu, pakietów, asmdef, wspólnych scen i prefabów oraz kasowania meta. Generuj próby kodem. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g16-redukcja-s25/WYNIKI.md. Bez push i scalania.
