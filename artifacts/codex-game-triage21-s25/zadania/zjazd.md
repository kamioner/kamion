# g21-zjazd-s25 · B-534 · DescentHold

Fala 21 · L (WORKING_VALUE). Cel gracza — Utrzymać hamowanie silnikiem na długim zjeździe.
Zależności — B-318 i tor F. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkt odniesienia w game/Assets/_Project — `Vehicle/Physics/Components/AmtController.cs`. Poza listą zapisu tylko odczyt. Podaj żądanie z DescentHold przez publiczne wejścia modelu w teście. Integracja z grą pozostaje u lidera. Zasil model masą z próby ManifestLoad. Porównuj te same warunki początkowe, wymuszenia i krok solvera. Rozróżnij wymuszoną ochronę obrotów i zmianę opcjonalną.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Vehicle/Physics/Components/DescentHold.cs`
- `game/Assets/_Project/Vehicle/Physics/Components/DescentHold.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave21DescentHoldTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave21DescentHoldTests.cs.meta`

## Odbiór
Na tym samym profilu spadku porównaj jazdę z żądaniem i bez. Zmierz czas bez momentu hamującego. Ogranicz przerwy od zbędnych zmian, zachowując ochronę obrotów. Porównaj pusty i pełny zestaw.
Dołącz przebiegi biegu, obrotów i momentu oraz sumy czasu przerw dla obu mas. Próba wymagająca ochrony obrotów musi zachować redukcję momentu.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g21-zjazd-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g21-zjazd-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-534 w docs/owner/BACKLOG-S24.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, bez importu świata, zmian ProjectSettings, Packages, asmdef, scen i prefabów. Zachowaj istniejące meta bez zmian. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g21-zjazd-s25/WYNIKI.md. Bez push i scalania.
