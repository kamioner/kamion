# g20-dylatacja-s25 · B-513 · Rozpoznać przejazd osi naczepy przez dylatację po dźwięku

Fala 20 · S (WORKING_VALUE). Cel gracza — Rozpoznać przejazd osi naczepy przez dylatację po dźwięku.
Zależności S24 — globalne próbki osi. Start niezależny na bazie po fali 19. Bez nowej decyzji właściciela.

## Zakres
Punkt odniesienia w repozytorium game/Assets/_Project/Gameplay/TrailerRattleGate.cs. Sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu. Dodaj samodzielną regułę oraz próbę EditMode na danych w pamięci. Podłączenie do gry zostaje u lidera.
Poza listą zapisu tylko odczyt. Bez zmian UI, ruchu AI i wspólnego bootstrapu.

Zwracaj zdarzenia z identyfikatorem osi, dylatacji i kierunku. Sprawdź oscylację próbki na granicy z tolerancją z danych. Bez klipów i zmian miksera.
Podaj globalne współrzędne double. Porównaj listy impulsów dla tego samego przejazdu z przesunięciem początku świata i bez niego.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/AxleJointCue.cs`
- `game/Assets/_Project/Gameplay/AxleJointCue.cs.meta`
- `game/Assets/_Project/Tests/EditMode/S24AxleJointCueTests.cs`
- `game/Assets/_Project/Tests/EditMode/S24AxleJointCueTests.cs.meta`

## Odbiór
Dla pary oś–szczelina wykryj przecięcie między próbkami. Lewy i prawy kontakt jednej osi dają jeden impuls, następna oś własny. Cofnięcie przez szczelinę ponawia sygnał, zmiana początku świata bez ruchu nie.

Parametry prób oznacz WORKING_VALUE. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g20-dylatacja-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g20-dylatacja-s25`. Dołącz XML i ślad przypadku granicznego.
Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-513 w docs/owner/BACKLOG-S24.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g20-dylatacja-s25/WYNIKI.md. Bez push i scalania.
