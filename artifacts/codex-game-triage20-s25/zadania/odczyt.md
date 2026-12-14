# g20-odczyt-s25 · B-515 · Ustalić, w której fazie kierowca czeka na Maczka

Fala 20 · M (WORKING_VALUE). Cel gracza — Ustalić, w której fazie kierowca czeka na Maczka.
Zależności S24 — P1, ślad syntetyczny. Start niezależny na bazie po fali 19. Bez nowej decyzji właściciela.

## Zakres
Punkt odniesienia w repozytorium game/Assets/_Project/World/Runtime/Streaming/WorldStreamer.cs. Sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu. Dodaj samodzielną regułę oraz próbę EditMode na danych w pamięci. Podłączenie do gry zostaje u lidera.
Poza listą zapisu tylko odczyt. Bez zmian UI, ruchu AI i wspólnego bootstrapu.

P1 z artifacts/codex-petla-maczka-s25/WYNIKI.md wyznacza osobne fazy load i aktywacji. Pokaż oś czasu dla dwóch równoczesnych odczytów. Nie wyciągaj wniosków o dysku z samego braku postępu.
Przeczytaj ADR 0235 i 0288. Użyj stabilnych ID i lokalnych danych próby. Bez zmian harmonogramu WorldStreamer.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/World/Runtime/Streaming/LoadPhaseTrace.cs`
- `game/Assets/_Project/World/Runtime/Streaming/LoadPhaseTrace.cs.meta`
- `game/Assets/_Project/Tests/EditMode/S24LoadPhaseTraceTests.cs`
- `game/Assets/_Project/Tests/EditMode/S24LoadPhaseTraceTests.cs.meta`

## Odbiór
Z próbek czasu, postępu operacji i bajtów procesu wyznacz najdłuższy odcinek bez zmiany postępu przed aktywacją. Rozróżnij rosnący licznik, stały i brak próbki. Oddziel aktywację, reset licznika i przeplatane ID. Nie przypisuj bajtów procesu do kafla.

Parametry prób oznacz WORKING_VALUE. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g20-odczyt-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g20-odczyt-s25`. Dołącz XML i ślad przypadku granicznego.
Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-515 w docs/owner/BACKLOG-S24.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g20-odczyt-s25/WYNIKI.md. Bez push i scalania.
