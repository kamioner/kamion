# g20-hala-s25 · B-509 · Dowieźć osprzęt do hali w Augustowie bez blokowania wyjazdu

Fala 20 · M (WORKING_VALUE). Cel gracza — Dowieźć osprzęt do hali w Augustowie bez blokowania wyjazdu.
Zależności S24 — Augustów A, B-303. Start niezależny na bazie po fali 19. Bez nowej decyzji właściciela.

## Zakres
Punkt odniesienia w repozytorium game/Assets/_Project/Gameplay/DockEnvelope.cs. Sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu. Dodaj samodzielną regułę oraz próbę EditMode na danych w pamięci. Podłączenie do gry zostaje u lidera.
Poza listą zapisu tylko odczyt. Bez zmian UI, ruchu AI i wspólnego bootstrapu.

Źródło research/podlasie/augustow/WYNIKI.md, pozycja A. Na prostokątach zbuduj korytarz pełnej szerokości zestawu. Osobno zbadaj przeszkodę za bramą. Nie modeluj rzeczywistych wymiarów.
Adresy, bramy i przejezdność pozostają UNVERIFIED. Firmy fikcyjne. Geometrię i ładunki testowe oznacz WORKING_VALUE.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/StraightExit.cs`
- `game/Assets/_Project/Gameplay/StraightExit.cs.meta`
- `game/Assets/_Project/Tests/EditMode/S24StraightExitTests.cs`
- `game/Assets/_Project/Tests/EditMode/S24StraightExitTests.cs.meta`

## Odbiór
Na planie stoczni A sprawdź prosty pas wyjazdowy od czoła zestawu do bramy. Odrzuć stanowisko z przeszkodą za obrysem doku, zaakceptuj po jej usunięciu. Obrót całego planu nie zmienia wyniku.

Parametry prób oznacz WORKING_VALUE. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g20-hala-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g20-hala-s25`. Dołącz XML i ślad przypadku granicznego.
Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-509 w docs/owner/BACKLOG-S24.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g20-hala-s25/WYNIKI.md. Bez push i scalania.
