# g22-chlodnia-s25 · B-525 · ColdChain

WSTRZYMANE · Szkic fali 22 · L (WORKING_VALUE). Cel gracza — Dowieźć twaróg z Łap do chłodni w Białymstoku.
Zależności S24 — B-510, Łapy. Start po potwierdzeniu wszystkich zależności i decyzji przez lidera.
Zatwierdzenie chłodni i danych Łap. Porównaj ślad ciągły ze wznowionym.

## Zakres
Punkt odniesienia tylko do odczytu w game/Assets/_Project — `Gameplay/DeliveryFlow.cs`. Dostarcz osobny moduł i próbę. Wpięcie do wspólnego kodu prowadzi lider.
D102. PLN, stała cena paliwa z danych, nowe oferty po 3 opłaconych dostawach klienta, jedna firma na profil, raport o północy symulacji. Parametry w danych.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/ColdChain.cs`
- `game/Assets/_Project/Gameplay/ColdChain.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave22ColdChainTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave22ColdChainTests.cs.meta`

## Odbiór
Odtwórz ślad temperatury partii. Zsumuj czas poza zakresem z danych mimo postoju i restartu, pauza nie nalicza. Luka w pomiarze daje brak oceny. Bez kar finansowych.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g22-chlodnia-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g22-chlodnia-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-525 w docs/owner/BACKLOG-S24.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, bez importu świata, zmian ProjectSettings, Packages, asmdef, scen i prefabów. Zachowaj istniejące meta bez zmian. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g22-chlodnia-s25/WYNIKI.md. Bez push i scalania.
