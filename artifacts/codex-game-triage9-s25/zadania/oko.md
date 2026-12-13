# B-007 · Wysokość oka kierowcy w porównaniach trasy

Zadanie `codex-g9-oko-s25` · S (WORKING_VALUE) · [Backlog S21](../../../docs/owner/BACKLOG-S21.md) · częściowo, do sprawdzenia Win64.

## Praca

Porównaj w Win64 wspólny punkt drogi z pozy fotograficznej i z kabiny dla P1B-007 oraz P1B-010. Jeśli kamera kontrolna przejmuje wysokość kabiny, rozdziel wybór pozy i dodaj regresję. Nie przesuwaj fotela.

## Odbiór

Podaj obie wysokości względem nawierzchni i błąd reprojekcji tych samych punktów. Przełączenie tam i z powrotem odtwarza pozę. P1B-018/019/020 poza pokryciem wykaż oddzielnie.

## Wyłączny zakres zapisu

- `game/Assets/_Project/Gameplay/Gate3Cameras.cs`
- `game/Assets/_Project/Tests/EditMode/Gate3CameraPoseTests.cs`

Jeśli poprawka zależy od objawu, najpierw go odtwórz. Gdy brak reprodukcji, zachowaj dowód i nie zmieniaj zachowania gry. Przyczyny poza zakresem zgłoś liderowi. Brak danych oznacz UNVERIFIED.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i ADR z wiersza B-007. Pracuj tylko na własnej gałęzi w osobnym worktree. Bez push, scalania, telefonów, zmian ustawień projektu, pakietów, asmdef i danych świata. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g9-oko-s25`. Po pracy zwolnij go tą samą komendą z -Release zamiast -Acquire. Wszystkie procesy na pierwszym planie.

Porównaj ten sam przebieg przed i po, także visual-qa High clear i overcast. Obejrzyj PNG. Zapisz SHA, wersję danych, parametry, wyniki i dowody w `artifacts/codex-g9-oko-s25/WYNIKI.md` oraz obok raportu. Po każdym kroku dopisz STATUS.md z następną komendą i zrób commit WIP.
