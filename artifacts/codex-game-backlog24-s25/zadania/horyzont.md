# g18-horyzont-s25 · B-502 · Doładować właściwy wyjazd na kolejnym okrążeniu

Fala 18 S24 · S (WORKING_VALUE). Zależności — B-401. Decyzja właściciela — Nie.

## Zakres
Punkt odniesienia w repozytorium game/Assets/_Project/World/Runtime/Streaming/LapCursor.cs. Sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu. Dodaj samodzielną regułę oraz próbę EditMode na danych w pamięci. Podłączenie do gry zostaje u lidera.

Zwróć indeks wizyty oraz skumulowany dystans do wjazdu. Oddziel powtórzenie ID od zapętlenia iteratora. Nie zastępuj LapCursor.

Do zapisu poza własnym STATUS.md i dowodami
- game/Assets/_Project/World/Runtime/Streaming/RouteHorizon.cs
- game/Assets/_Project/World/Runtime/Streaming/RouteHorizon.cs.meta
- game/Assets/_Project/Tests/EditMode/S24RouteHorizonTests.cs
- game/Assets/_Project/Tests/EditMode/S24RouteHorizonTests.cs.meta

## Odbiór
Rozwiń ciąg A–B–A–C od drugiego A według metrów wzdłuż drogi. Zwróć C bez B, choć B leży bliżej w linii prostej. Zamknięty koniec planu zatrzymuje skan nawet przy zerowych długościach.

Parametry prób oznacz WORKING_VALUE. Przed Unity sprawdź PHONE_RUN i zajmij slot przez pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-horyzont-s25. Uruchom pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64. W finally zwolnij slot przez pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-horyzont-s25. Dołącz XML i ślad przypadku granicznego.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-502 w docs/owner/BACKLOG-S24.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-horyzont-s25/WYNIKI.md. Bez push i scalania.
