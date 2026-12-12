# B-159 · Jak znaleźć przewóz na pełnej mapie

S (WORKING_VALUE) · Integracja · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 8fd142d30.
Wynik offline już istnieje. Zacznij od raportu artifacts/codex-b159-s25/WYNIKI.md i sprawdź stan bieżącego Win64.

## Zakres

Sprawdź §2.7 na aktywnej mapie. Dodaj próbę przejścia od zwykłego celu do syntetycznej zatwierdzonej oferty i powrotu po zmianie naczepy. Uzgodnij instrukcję z rzeczywistymi komunikatami bez zmian w dostępności ofert.

Dodaj regresję PlayMode. Zmiany produkcyjne ogranicz do odtworzonego problemu. Jeśli próba przechodzi, zachowaj test i dowód bez strojenia parametrów.

## Pliki do zapisu

- `docs/owner/JAK-GRAC-PC.md`
- `game/Assets/_Project/Tests/PlayMode/NavTripTests.cs`

## Odbiór

Na placu z właściwą naczepą można wybrać kurs. Poza placem i przy złej naczepie zostają zwykłe cele. Po utracie legalnej trasy opis prowadzi do widocznego komunikatu i wyjaśnia ponowne wyszukanie. Dołącz kadry i wynik NavTripTests.

Po sprawdzeniu PHONE_RUN zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b159-przewoz`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter NavTripTests`. Jeden proces Unity na katalog, na pierwszym planie. Wykonaj visual-qa High clear i overcast przed i po, obejrzyj PNG. Zwolnij slot tą samą komendą z -Release zamiast -Acquire.

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, AGENT-RULES i docs/06. Bez zmian kafli, generatorów, scen, prefabów, ProjectSettings, Packages i asmdef. Po każdym kroku commit WIP i własny STATUS.md z następną komendą. W artifacts/b159-przewoz/WYNIKI.md podaj SHA, wersję danych, wynik przed i po, dowody oraz braki jako UNVERIFIED. Bez scalania i push.
