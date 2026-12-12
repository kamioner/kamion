# B-107 · Przejścia modeli aut przy mijaniu

Zadanie `codex-g9-auta-s25` · M (WORKING_VALUE) · [Backlog S21](../../../docs/owner/BACKLOG-S21.md) · otwarty zakres pomiaru, próba pomocnicza PC według D73. Wynik mobilny pozostaje UNVERIFIED.

## Praca

Nagraj dojazd i oddalanie od zaparkowanego auta i vana na PC Low. Odczytaj rzeczywiste odległości zmiany LOD. Przy rozjeździe progów popraw regułę widoczności auta i jego cienia kontaktowego.

## Odbiór

Na klatkach po obu stronach progu brak pustej klatki i osieroconego cienia. Test obejmuje również ciągnik i naczepę jako kontrolę. Porównaj liczbę instancji i czas GPU.

## Wyłączny zakres zapisu

- `game/Assets/_Project/World/Runtime/WorldPropTierPolicy.cs`
- `game/Assets/_Project/Tests/EditMode/WorldPropTierPolicyTests.cs`

Jeśli poprawka zależy od objawu, najpierw go odtwórz. Gdy brak reprodukcji, zachowaj dowód i nie zmieniaj zachowania gry. Przyczyny poza zakresem zgłoś liderowi. Brak danych oznacz UNVERIFIED.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i ADR z wiersza B-107. Pracuj tylko na własnej gałęzi w osobnym worktree. Bez push, scalania, telefonów, zmian ustawień projektu, pakietów, asmdef i danych świata. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g9-auta-s25`. Po pracy zwolnij go tą samą komendą z -Release zamiast -Acquire. Wszystkie procesy na pierwszym planie.

Porównaj ten sam przebieg przed i po, także visual-qa High clear i overcast. Obejrzyj PNG. Zapisz SHA, wersję danych, parametry, wyniki i dowody w `artifacts/codex-g9-auta-s25/WYNIKI.md` oraz obok raportu. Po każdym kroku dopisz STATUS.md z następną komendą i zrób commit WIP.
