# g18-paczki-s25 · B-904 · Przejechać przez granicę paczek z identycznymi lokalnymi numerami dróg

Fala 18 · M (WORKING_VALUE). Zależności obejmują ADR 0288. Bez nowej decyzji właściciela dla próby offline.

## Zakres
Na granicach podstaw różne wyjścia dla tego samego indeksu. Dołącz ślad trafień cache i kolejność portali przy przejeździe powrotnym. Nie zmieniaj formatu paczek.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/World/Runtime/Streaming/RouteLinks.cs`
- `game/Assets/_Project/World/Runtime/Streaming/RegionPageCache.cs`
- `game/Assets/_Project/Tests/EditMode/B904Tests.cs`
- `game/Assets/_Project/Tests/EditMode/B904Tests.cs.meta`

## Odbiór
Na ciągu miasto–wieś–miasteczko nadaj drogom ten sam indeks lokalny. Usuń środkową stronę z cache i wczytaj ponownie. W obu kierunkach porównaj pełne pary region i droga z wzorcem.

Najpierw odtwórz przypadek na bazie i sprawdź istniejące testy. Jeżeli obejmują cały warunek, podaj test i dowód zamiast powtarzać implementację. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-paczki-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-paczki-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na scenie testowej High clear i overcast, obejrzyj PNG.

Pracuj na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-904 w docs/owner/BACKLOG-S28.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-paczki-s25/WYNIKI.md. Bez push i scalania.
