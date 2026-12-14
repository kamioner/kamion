# g18-komplet-s25 · B-514 · Wznowić grę z właściwym zestawem plików firmy

Fala 18 S24 · M (WORKING_VALUE). Zależności — D102, sztuczne nagłówki. Decyzja właściciela — Nie.

## Zakres
Punkt odniesienia w repozytorium game/Assets/_Project/Core/DriveCheckpoint.cs. Sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu. Dodaj samodzielną regułę oraz próbę EditMode na danych w pamięci. Podłączenie do gry zostaje u lidera.

Operuj na liście nagłówków bez otwierania zapisów gracza. Zmień kolejność listy i powtórz wybór. Podwójny sprzeczny nagłówek nie może dać pozornie kompletnego zapisu.

Do zapisu poza własnym STATUS.md i dowodami
- game/Assets/_Project/Core/SaveCohort.cs
- game/Assets/_Project/Core/SaveCohort.cs.meta
- game/Assets/_Project/Tests/EditMode/S24SaveCohortTests.cs
- game/Assets/_Project/Tests/EditMode/S24SaveCohortTests.cs.meta

## Odbiór
Porównaj nagłówki kursu, ciągnika i księgi według profilu i generacji. Przy brakującym nowym członie zwróć poprzedni kompletny zestaw. Nigdy nie uzupełniaj go plikiem innego profilu. Brak kompletu zwraca przyczynę bez zapisu.

Parametry prób oznacz WORKING_VALUE. Przed Unity sprawdź PHONE_RUN i zajmij slot przez pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-komplet-s25. Uruchom pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64. W finally zwolnij slot przez pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-komplet-s25. Dołącz XML i ślad przypadku granicznego.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-514 w docs/owner/BACKLOG-S24.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-komplet-s25/WYNIKI.md. Bez push i scalania.
