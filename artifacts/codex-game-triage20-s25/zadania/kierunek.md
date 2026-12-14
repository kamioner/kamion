# g20-kierunek-s25 · B-512 · Nie stracić napędu przez przypadkowe wrzucenie wstecznego w ruchu

Fala 20 · M (WORKING_VALUE). Cel gracza — Nie stracić napędu przez przypadkowe wrzucenie wstecznego w ruchu.
Zależności S24 — D56, wejście PC. Start niezależny na bazie po fali 19. Bez nowej decyzji właściciela.

## Zakres
Punkt odniesienia w repozytorium game/Assets/_Project/Vehicle/Physics/Components/AmtController.cs. Sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu. Dodaj samodzielną regułę oraz próbę EditMode na danych w pamięci. Podłączenie do gry zostaje u lidera.
Poza listą zapisu tylko odczyt. Bez zmian UI, ruchu AI i wspólnego bootstrapu.

Zwracaj dopuszczoną komendę i przyczynę odrzucenia na granicy wejścia. Rozróżnij przytrzymanie od nowego naciśnięcia. Nie modyfikuj solvera ani przełożeń.
D56 i D73. Odtwórz wejście PC przez warstwę sterowania. Porównaj stan selektora i bieg przed odrzuceniem oraz po nim.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Vehicle/Physics/Components/DirectionRequest.cs`
- `game/Assets/_Project/Vehicle/Physics/Components/DirectionRequest.cs.meta`
- `game/Assets/_Project/Tests/EditMode/S24DirectionRequestTests.cs`
- `game/Assets/_Project/Tests/EditMode/S24DirectionRequestTests.cs.meta`

## Odbiór
Na śladzie jazdy do przodu odrzuć żądanie R powyżej granicy z danych. Po zatrzymaniu nie wykonuj starej komendy. Nowe R przy spełnionych warunkach przyjmij. Powtórz symetrycznie dla D. Sprawdź najpierw istniejące blokady skrzyni.

Parametry prób oznacz WORKING_VALUE. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g20-kierunek-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g20-kierunek-s25`. Dołącz XML i ślad przypadku granicznego.
Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-512 w docs/owner/BACKLOG-S24.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g20-kierunek-s25/WYNIKI.md. Bez push i scalania.
