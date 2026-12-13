# g15-deszcz-s25 · B-311 · Narastanie deszczu

Fala 15 · S (WORKING_VALUE). Bez zależności od innych kart i bez decyzji właściciela. Cel gracza — poczuć stopniową zmianę warunków podczas opadu i schnięcia.

## Zakres
Punkt odniesienia w repozytorium `game/Assets/_Project/Core/RoadWetness.cs` (tylko odczyt).
Obliczaj przebieg z czasu symulacji. Bez zapisu globalnego RoadWetness i zmian kontraktu B-183.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Core/RainTransition.cs`
- `game/Assets/_Project/Core/RainTransition.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave15RainTransitionTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave15RainTransitionTests.cs.meta`

## Odbiór
Dla podanych czasów zwilżania i schnięcia porównaj jeden krok z podzielonym krokiem w granicy precyzji float. Odwróć opad w połowie bez skoku. Pauza zatrzymuje przebieg, wynik mieści się w zakresie RoadWetness.

Użyj izolowanej próby EditMode. Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g15-deszcz-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g15-deszcz-s25`. Dołącz XML i przypadki graniczne.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-311 w docs/owner/BACKLOG-S22.md (jeśli brakuje, pobierz treść od lidera). Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g15-deszcz-s25/WYNIKI.md. Bez push i scalania.
