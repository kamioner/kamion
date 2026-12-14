# g20-postep-s25 · B-505 · Wiedzieć ile opłaconych kursów brakuje do stałego klienta

Fala 20 · S (WORKING_VALUE). Cel gracza — Wiedzieć ile opłaconych kursów brakuje do stałego klienta.
Zależności S24 — B-405, D102. Start niezależny na bazie po fali 19. Bez nowej decyzji właściciela.

## Zakres
Punkt odniesienia w repozytorium game/Assets/_Project/Gameplay/PaidClients.cs. Sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu. Dodaj samodzielną regułę oraz próbę EditMode na danych w pamięci. Podłączenie do gry zostaje u lidera.
Poza listą zapisu tylko odczyt. Bez zmian UI, ruchu AI i wspólnego bootstrapu.

Przygotuj historię klienta z opłaconą pozycją o wartości zero i nieopłaconą pozycją. Korzystaj z semantyki Payment.HasValue oraz istniejącego grupowania. Dołącz tabelę wejście → pozostało.
D102 obowiązuje. PLN, stała cena paliwa z danych, nowe oferty po 3 opłaconych dostawach klienta, jedna firma na profil, raport o północy symulacji. Parametry pobieraj z danych. Bez zapisu do profilu.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/ClientProgress.cs`
- `game/Assets/_Project/Gameplay/ClientProgress.cs.meta`
- `game/Assets/_Project/Tests/EditMode/S24ClientProgressTests.cs`
- `game/Assets/_Project/Tests/EditMode/S24ClientProgressTests.cs.meta`

## Odbiór
Z wierszy PaidClients wylicz brakujące kursy przy progu D102 i innym progu testowym. Wynik maleje do zera, bez ujemnych wartości. Pokaż też klienta bez historii, pomiń sieroty. Nie otwieraj ofert.

Parametry prób oznacz WORKING_VALUE. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g20-postep-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g20-postep-s25`. Dołącz XML i ślad przypadku granicznego.
Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-505 w docs/owner/BACKLOG-S24.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g20-postep-s25/WYNIKI.md. Bez push i scalania.
