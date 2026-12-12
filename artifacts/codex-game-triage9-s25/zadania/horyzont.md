# B-017 · Linia lasu widziana z kabiny

Zadanie `codex-g9-horyzont-s25` · M (WORKING_VALUE) · [Backlog S21](../../../docs/owner/BACKLOG-S21.md) · otwarty etap po redo. Wymaga aktualnej migawki od lidera. Nie buduj kafli.

## Praca

Po imporcie C nagraj zbliżenie do 6BC0 i przejście HLOD na Low. Oddziel płaski obrys siatki od pasma tworzonego przez jednolite oświetlenie. Przy potwierdzonym błędzie cieniowania popraw odpowiedź koron na światło.

## Odbiór

Porównaj profil jasności wzdłuż koron i sekwencję przejścia. Bez rozbłysku i nowego szwu. Zmierz koszt GPU. Defekt samej geometrii przekaż z kadrem i odległością.

## Wyłączny zakres zapisu

- `game/Assets/_Project/Rendering/Shaders/ForestCanopy.shader`

Jeśli poprawka zależy od objawu, najpierw go odtwórz. Gdy brak reprodukcji, zachowaj dowód i nie zmieniaj zachowania gry. Przyczyny poza zakresem zgłoś liderowi. Brak danych oznacz UNVERIFIED.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i ADR z wiersza B-017. Pracuj tylko na własnej gałęzi w osobnym worktree. Bez push, scalania, telefonów, zmian ustawień projektu, pakietów, asmdef i danych świata. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g9-horyzont-s25`. Po pracy zwolnij go tą samą komendą z -Release zamiast -Acquire. Wszystkie procesy na pierwszym planie.

Porównaj ten sam przebieg przed i po, także visual-qa High clear i overcast. Obejrzyj PNG. Zapisz SHA, wersję danych, parametry, wyniki i dowody w `artifacts/codex-g9-horyzont-s25/WYNIKI.md` oraz obok raportu. Po każdym kroku dopisz STATUS.md z następną komendą i zrób commit WIP.
