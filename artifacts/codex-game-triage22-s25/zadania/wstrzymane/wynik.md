# g22-wynik-s25 · B-522 · MarginVariance

WSTRZYMANE · Szkic fali 22 · M (WORKING_VALUE). Cel gracza — Zobaczyć rzeczywisty wynik przewozu względem prognozy.
Zależności S24 — B-506, B-322, B-424. Start po potwierdzeniu wszystkich zależności i decyzji przez lidera.
Brak FuelLedger z B-322. Zmianę objętości rozlicz po cenie oferty, zmianę ceny po rzeczywistej objętości.

## Zakres
Punkt odniesienia tylko do odczytu w game/Assets/_Project — `Gameplay/OfferMargin.cs`. Dostarcz osobny moduł i próbę. Wpięcie do wspólnego kodu prowadzi lider.
D102. PLN, stała cena paliwa z danych, nowe oferty po 3 opłaconych dostawach klienta, jedna firma na profil, raport o północy symulacji. Parametry w danych.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/MarginVariance.cs`
- `game/Assets/_Project/Gameplay/MarginVariance.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave22MarginVarianceTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave22MarginVarianceTests.cs.meta`

## Odbiór
Porównaj zamrożoną ofertę z wypłatą i przypisanymi zakupami. Rozłóż różnicę na zmianę litrów, ceny oraz frachtu. Suma składników odtwarza różnicę PLN. Niepełny zestaw zgłoś bez podstawiania zera.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g22-wynik-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g22-wynik-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-522 w docs/owner/BACKLOG-S24.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, bez importu świata, zmian ProjectSettings, Packages, asmdef, scen i prefabów. Zachowaj istniejące meta bez zmian. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g22-wynik-s25/WYNIKI.md. Bez push i scalania.
