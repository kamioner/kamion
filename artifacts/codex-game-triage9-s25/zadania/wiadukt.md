# B-108 · Migotanie cieni pod wiaduktem

Zadanie `codex-g9-wiadukt-s25` · M (WORKING_VALUE) · [Backlog S21](../../../docs/owner/BACKLOG-S21.md) · otwarty zakres pomiaru, próba pomocnicza PC według D73. Wynik mobilny pozostaje UNVERIFIED.

## Praca

Przejedź pod wiaduktem na Low przy stałym słońcu. Wyodrębnij cień cienkiego elementu przez A/B z wyłączonym rzucaniem przez ten prototyp. Po potwierdzeniu błędnej klasyfikacji zsynchronizuj regułę i audyt.

## Odbiór

Pokaż serię klatek z tą samą łatą asfaltu. Zanika przerywany cień cienkiego elementu, pozostają cień przęsła i podpór. Test porównuje klasyfikację obu rozmiarów i High.

## Wyłączny zakres zapisu

- `game/Assets/_Project/Rendering/Runtime/ThinShadowCasterPolicy.cs`
- `game/Assets/_Project/Tests/EditMode/ThinShadowCasterTests.cs`
- `tools/rendering/thin_shadow_audit.py`

Jeśli poprawka zależy od objawu, najpierw go odtwórz. Gdy brak reprodukcji, zachowaj dowód i nie zmieniaj zachowania gry. Przyczyny poza zakresem zgłoś liderowi. Brak danych oznacz UNVERIFIED.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i ADR z wiersza B-108. Pracuj tylko na własnej gałęzi w osobnym worktree. Bez push, scalania, telefonów, zmian ustawień projektu, pakietów, asmdef i danych świata. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g9-wiadukt-s25`. Po pracy zwolnij go tą samą komendą z -Release zamiast -Acquire. Wszystkie procesy na pierwszym planie.

Porównaj ten sam przebieg przed i po, także visual-qa High clear i overcast. Obejrzyj PNG. Zapisz SHA, wersję danych, parametry, wyniki i dowody w `artifacts/codex-g9-wiadukt-s25/WYNIKI.md` oraz obok raportu. Po każdym kroku dopisz STATUS.md z następną komendą i zrób commit WIP.
