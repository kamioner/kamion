# g18-hala-s25 · B-509 · Dowieźć osprzęt do hali w Augustowie bez blokowania wyjazdu

Fala 18 S24 · M (WORKING_VALUE). Zależności — Augustów A, B-303. Decyzja właściciela — Nie.

## Zakres
Punkt odniesienia w repozytorium game/Assets/_Project/Gameplay/DockEnvelope.cs. Sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu. Dodaj samodzielną regułę oraz próbę EditMode na danych w pamięci. Podłączenie do gry zostaje u lidera.

Źródło research/podlasie/augustow/WYNIKI.md, pozycja A. Na prostokątach zbuduj korytarz pełnej szerokości zestawu. Osobno zbadaj przeszkodę za bramą. Nie modeluj rzeczywistych wymiarów.

Do zapisu poza własnym STATUS.md i dowodami
- game/Assets/_Project/Gameplay/StraightExit.cs
- game/Assets/_Project/Gameplay/StraightExit.cs.meta
- game/Assets/_Project/Tests/EditMode/S24StraightExitTests.cs
- game/Assets/_Project/Tests/EditMode/S24StraightExitTests.cs.meta

## Odbiór
Na planie stoczni A sprawdź prosty pas wyjazdowy od czoła zestawu do bramy. Odrzuć stanowisko z przeszkodą za obrysem doku, zaakceptuj po jej usunięciu. Obrót całego planu nie zmienia wyniku.

Parametry prób oznacz WORKING_VALUE. Przed Unity sprawdź PHONE_RUN i zajmij slot przez pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-hala-s25. Uruchom pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64. W finally zwolnij slot przez pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-hala-s25. Dołącz XML i ślad przypadku granicznego.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-509 w docs/owner/BACKLOG-S24.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-hala-s25/WYNIKI.md. Bez push i scalania.
