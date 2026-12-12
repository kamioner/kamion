# B-115 · Rytm obrazu w lusterkach High

Zadanie `codex-g9-lustra-s25` · M (WORKING_VALUE) · [Backlog S21](../../../docs/owner/BACKLOG-S21.md) · otwarty zakres pomiaru, próba pomocnicza PC według D73. Wynik mobilny pozostaje UNVERIFIED.

## Praca

Rozszerz pomiar o odstęp między odświeżeniami każdego widocznego lustra i liczbę renderów na klatkę. Porównaj warianty 3 i 2 w tym samym skręcie z naczepą. Limit dwóch już opisano w RenderTextureMirror. Pozostaw profil produkcyjny bez zmian.

## Odbiór

Raport pokazuje najdłuższą przerwę osobno dla II i IV, pomija czas poza kadrem i wykazuje każde przekroczenie limitu. Dla próby 30 FPS budżet wyprowadź z 30, bez oceny względem 60. Bez decyzji o menu.

## Wyłączny zakres zapisu

- `game/Assets/_Project/Editor/VisualQA/MirrorBudgetProfiler.cs`

Jeśli poprawka zależy od objawu, najpierw go odtwórz. Gdy brak reprodukcji, zachowaj dowód i nie zmieniaj zachowania gry. Przyczyny poza zakresem zgłoś liderowi. Brak danych oznacz UNVERIFIED.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i ADR z wiersza B-115. Pracuj tylko na własnej gałęzi w osobnym worktree. Bez push, scalania, telefonów, zmian ustawień projektu, pakietów, asmdef i danych świata. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g9-lustra-s25`. Po pracy zwolnij go tą samą komendą z -Release zamiast -Acquire. Wszystkie procesy na pierwszym planie.

Porównaj ten sam przebieg przed i po, także visual-qa High clear i overcast. Obejrzyj PNG. Zapisz SHA, wersję danych, parametry, wyniki i dowody w `artifacts/codex-g9-lustra-s25/WYNIKI.md` oraz obok raportu. Po każdym kroku dopisz STATUS.md z następną komendą i zrób commit WIP.
