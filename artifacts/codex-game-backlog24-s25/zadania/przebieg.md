# g18-przebieg-s25 · B-507 · Rozdzielić przebieg firmy na jazdę z towarem i na pusto

Fala 18 S24 · S (WORKING_VALUE). Zależności — B-301, próbki dystansu. Decyzja właściciela — Nie.

## Zakres
Punkt odniesienia w repozytorium game/Assets/_Project/Gameplay/DeliveryFlow.cs. Sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu. Dodaj samodzielną regułę oraz próbę EditMode na danych w pamięci. Podłączenie do gry zostaje u lidera.

Wyprowadź obie sumy z uporządkowanej sekwencji odczytów na granicach stanów. Nie wyceniaj pustego przejazdu, D102 nie ustala kosztu kilometra.

Do zapisu poza własnym STATUS.md i dowodami
- game/Assets/_Project/Gameplay/EmptyMileage.cs
- game/Assets/_Project/Gameplay/EmptyMileage.cs.meta
- game/Assets/_Project/Tests/EditMode/S24EmptyMileageTests.cs
- game/Assets/_Project/Tests/EditMode/S24EmptyMileageTests.cs.meta

## Odbiór
Podziel przyrosty drogomierza w punktach załadunku i oddania. Dojazd i powrót trafiają do pustych kilometrów, suma kategorii równa całemu dystansowi. Powtórzenie próbki nic nie dodaje, spadek licznika zgłasza przerwę.

Parametry prób oznacz WORKING_VALUE. Przed Unity sprawdź PHONE_RUN i zajmij slot przez pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-przebieg-s25. Uruchom pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64. W finally zwolnij slot przez pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-przebieg-s25. Dołącz XML i ślad przypadku granicznego.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-507 w docs/owner/BACKLOG-S24.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-przebieg-s25/WYNIKI.md. Bez push i scalania.
