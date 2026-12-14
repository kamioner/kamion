# g20-rezerwacje-s25 · B-503 · Zostawić miejsce na drogę podczas doczytywania wsi

Fala 20 · M (WORKING_VALUE). Cel gracza — Zostawić miejsce na drogę podczas doczytywania wsi.
Zależności S24 — budżet z danych. Start niezależny na bazie po fali 19. Bez nowej decyzji właściciela.

## Zakres
Punkt odniesienia w repozytorium game/Assets/_Project/World/Runtime/Streaming/StreamingPolicy.cs. Sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu. Dodaj samodzielną regułę oraz próbę EditMode na danych w pamięci. Podłączenie do gry zostaje u lidera.
Poza listą zapisu tylko odczyt. Bez zmian UI, ruchu AI i wspólnego bootstrapu.

Ślad ma zawierać stan przed i po rezerwacji, odmowie, anulowaniu i przejściu do Ready. Kontroluj przepełnienie przy dodawaniu kosztów. Bez własnego limitu PC.
Przeczytaj ADR 0235 i 0288. Użyj stabilnych ID i lokalnych danych próby. Bez zmian harmonogramu WorldStreamer.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/World/Runtime/Streaming/LoadCommitments.cs`
- `game/Assets/_Project/World/Runtime/Streaming/LoadCommitments.cs.meta`
- `game/Assets/_Project/Tests/EditMode/S24LoadCommitmentsTests.cs`
- `game/Assets/_Project/Tests/EditMode/S24LoadCommitmentsTests.cs.meta`

## Odbiór
Zsumuj bajty aktywne i zarezerwowane przez trwające odczyty według ID i wariantu. Dwa żądania osobno mieszczą się w limicie, razem drugie czeka. Po błędzie pierwszego zwolnij rezerwację raz. Przejście do Ready nie podwaja sumy.

Parametry prób oznacz WORKING_VALUE. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g20-rezerwacje-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g20-rezerwacje-s25`. Dołącz XML i ślad przypadku granicznego.
Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-503 w docs/owner/BACKLOG-S24.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g20-rezerwacje-s25/WYNIKI.md. Bez push i scalania.
