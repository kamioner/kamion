# B-027 · Dwie strony znaku postoju

Zadanie `codex-g9-postoj-s25` · S (WORKING_VALUE) · [Backlog S21](../../../docs/owner/BACKLOG-S21.md) · otwarty etap po redo. Wymaga aktualnej migawki od lidera. Nie buduj kafli.

## Praca

Po imporcie C 1_4 i 6_6 obejrzyj trzy kotwice z obu kierunków. Jeśli rewers jest lustrzany lub znika z powodu orientacji ściany, skoryguj wybór strony w shaderze. Nie zmieniaj kotwic.

## Odbiór

D-19 od przodu i D-20 od tyłu są czytelne i nie przebijają się wzajemnie. Zmierz wysokość od gotowej nawierzchni i podaj wynik dla każdej kotwicy. Sprawdź też znak jednostronny.

## Wyłączny zakres zapisu

- `game/Assets/_Project/Rendering/Shaders/FurnitureSign.shader`

Jeśli poprawka zależy od objawu, najpierw go odtwórz. Gdy brak reprodukcji, zachowaj dowód i nie zmieniaj zachowania gry. Przyczyny poza zakresem zgłoś liderowi. Brak danych oznacz UNVERIFIED.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i ADR z wiersza B-027. Pracuj tylko na własnej gałęzi w osobnym worktree. Bez push, scalania, telefonów, zmian ustawień projektu, pakietów, asmdef i danych świata. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g9-postoj-s25`. Po pracy zwolnij go tą samą komendą z -Release zamiast -Acquire. Wszystkie procesy na pierwszym planie.

Porównaj ten sam przebieg przed i po, także visual-qa High clear i overcast. Obejrzyj PNG. Zapisz SHA, wersję danych, parametry, wyniki i dowody w `artifacts/codex-g9-postoj-s25/WYNIKI.md` oraz obok raportu. Po każdym kroku dopisz STATUS.md z następną komendą i zrób commit WIP.
