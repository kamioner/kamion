# g22-limit-s25 · B-526 · SpendLimit

WSTRZYMANE · Szkic fali 22 · M (WORKING_VALUE). Cel gracza — Zatankować za wybraną kwotę PLN.
Zależności S24 — B-333, B-506. Start po potwierdzeniu wszystkich zależności i decyzji przez lidera.
Potwierdzenie B-333 oraz decyzja o kroku i zaokrągleniu. Porównaj sąsiednie dawki na granicy limitu.

## Zakres
Punkt odniesienia tylko do odczytu w game/Assets/_Project — `Gameplay/FuelQuote.cs`. Dostarcz osobny moduł i próbę. Wpięcie do wspólnego kodu prowadzi lider.
D102. PLN, stała cena paliwa z danych, nowe oferty po 3 opłaconych dostawach klienta, jedna firma na profil, raport o północy symulacji. Parametry w danych.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/SpendLimit.cs`
- `game/Assets/_Project/Gameplay/SpendLimit.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave22SpendLimitTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave22SpendLimitTests.cs.meta`

## Odbiór
Ogranicz dolewkę jednocześnie wolną pojemnością i kwotą przy stałej cenie D102. Zbadaj granicę grosza, zerowy limit i pełny zbiornik. Należność nigdy nie przewyższa limitu.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g22-limit-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g22-limit-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-526 w docs/owner/BACKLOG-S24.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, bez importu świata, zmian ProjectSettings, Packages, asmdef, scen i prefabów. Zachowaj istniejące meta bez zmian. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g22-limit-s25/WYNIKI.md. Bez push i scalania.
