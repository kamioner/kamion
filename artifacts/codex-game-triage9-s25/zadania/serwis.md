# B-034 · Widoczność serwisu przy drodze

Zadanie `codex-g9-serwis-s25` · S (WORKING_VALUE) · [Backlog S21](../../../docs/owner/BACKLOG-S21.md) · otwarty etap po redo. Wymaga aktualnej migawki od lidera. Nie buduj kafli.

## Praca

Po odświeżeniu biblioteki i C 3_5 porównaj oba LOD salonów #21 i #22 podczas mijania. Jeśli dach staje się nieprzezroczysty przez przypisanie materiału, popraw mapowanie tej rodziny i dodaj test.

## Odbiór

Z drogi napis SERWIS czytelny bez odbicia lustrzanego, szkło pozostaje przezroczyste po zmianie LOD, płot nie przecina wjazdu. Porównaj High i Low oraz kontrolny budynek bez szkła.

## Wyłączny zakres zapisu

- `game/Assets/_Project/World/Import/WorldPbrMaterials.cs`
- `game/Assets/_Project/Tests/EditMode/WorldPbrTintTests.cs`

Jeśli poprawka zależy od objawu, najpierw go odtwórz. Gdy brak reprodukcji, zachowaj dowód i nie zmieniaj zachowania gry. Przyczyny poza zakresem zgłoś liderowi. Brak danych oznacz UNVERIFIED.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i ADR z wiersza B-034. Pracuj tylko na własnej gałęzi w osobnym worktree. Bez push, scalania, telefonów, zmian ustawień projektu, pakietów, asmdef i danych świata. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g9-serwis-s25`. Po pracy zwolnij go tą samą komendą z -Release zamiast -Acquire. Wszystkie procesy na pierwszym planie.

Porównaj ten sam przebieg przed i po, także visual-qa High clear i overcast. Obejrzyj PNG. Zapisz SHA, wersję danych, parametry, wyniki i dowody w `artifacts/codex-g9-serwis-s25/WYNIKI.md` oraz obok raportu. Po każdym kroku dopisz STATUS.md z następną komendą i zrób commit WIP.
