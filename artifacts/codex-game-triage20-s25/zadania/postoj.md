# g20-postoj-s25 · B-511 · Dojechać na parking przed końcem dostępnego paliwa

Fala 20 · M (WORKING_VALUE). Cel gracza — Dojechać na parking przed końcem dostępnego paliwa.
Zależności S24 — koszty i dostęp z grafu próbnego. Start niezależny na bazie po fali 19. Bez nowej decyzji właściciela.

## Zakres
Punkt odniesienia w repozytorium game/Assets/_Project/Core/Navigation/RoutePath.cs. Sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu. Dodaj samodzielną regułę oraz próbę EditMode na danych w pamięci. Podłączenie do gry zostaje u lidera.
Poza listą zapisu tylko odczyt. Bez zmian UI, ruchu AI i wspólnego bootstrapu.

Przyjmij kierunkową listę kandydatów z kilometrażem, kosztem odgałęzienia i statusem dostępu. Zbadaj brak osiągalnych miejsc. Bez wyznaczania nowej trasy i bez kalibracji spalania.
Użyj grafu próbnego Białystok–S8–DW671–Tykocin. Zapisz koszt narastający i koszt dojazdu osobno dla każdego postoju.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Core/Navigation/ReachableStop.cs`
- `game/Assets/_Project/Core/Navigation/ReachableStop.cs.meta`
- `game/Assets/_Project/Tests/EditMode/S24ReachableStopTests.cs`
- `game/Assets/_Project/Tests/EditMode/S24ReachableStopTests.cs.meta`

## Odbiór
Na uporządkowanych odcinkach z kosztami w litrach znajdź ostatni osiągalny postój wraz z dojazdem z drogi. Dokładna równość wystarcza, brak kosztu przerywa prognozę. Odrzuć bliski parking na przeciwnej jezdni bez łącznika.

Parametry prób oznacz WORKING_VALUE. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g20-postoj-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g20-postoj-s25`. Dołącz XML i ślad przypadku granicznego.
Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-511 w docs/owner/BACKLOG-S24.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g20-postoj-s25/WYNIKI.md. Bez push i scalania.
