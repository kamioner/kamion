# g18-okno-s25 · B-501 · Przygotować Maczka zanim zabraknie drogi

Fala 18 S24 · M (WORKING_VALUE). Zależności — P1. Decyzja właściciela — Nie.

## Zakres
Punkt odniesienia w repozytorium game/Assets/_Project/World/Runtime/Streaming/PortalReserve.cs. Sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu. Dodaj samodzielną regułę oraz próbę EditMode na danych w pamięci. Podłączenie do gry zostaje u lidera.

Weź pary load i aktywacja z P1 w artifacts/codex-petla-maczka-s25/WYNIKI.md (120773 + 554 ms i 1336 + 469 ms). Pokaż obie wartości graniczne oraz przypadek dokładnej równości. Zapas bezpieczeństwa wprowadzaj jako parametr.

Do zapisu poza własnym STATUS.md i dowodami
- game/Assets/_Project/World/Runtime/Streaming/PrefetchWindow.cs
- game/Assets/_Project/World/Runtime/Streaming/PrefetchWindow.cs.meta
- game/Assets/_Project/Tests/EditMode/S24PrefetchWindowTests.cs
- game/Assets/_Project/Tests/EditMode/S24PrefetchWindowTests.cs.meta

## Odbiór
Dla odległości po trasie i dodatniej prędkości porównaj czas do szwu z kosztem load plus aktywacja. Odtwórz oba ślady P1 przy tym samym czasie dojazdu pomiędzy kosztami. Tylko wolniejszy wymaga startu teraz. Postój bez dzielenia przez zero, brak próbki oznacz jako nieznany.

Parametry prób oznacz WORKING_VALUE. Przed Unity sprawdź PHONE_RUN i zajmij slot przez pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-okno-s25. Uruchom pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64. W finally zwolnij slot przez pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-okno-s25. Dołącz XML i ślad przypadku granicznego.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-501 w docs/owner/BACKLOG-S24.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-okno-s25/WYNIKI.md. Bez push i scalania.
