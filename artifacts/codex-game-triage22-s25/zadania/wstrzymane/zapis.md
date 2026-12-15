# g22-zapis-s25 · B-544 · SaveCommit

WSTRZYMANE · Szkic fali 22 · L (WORKING_VALUE). Cel gracza — Wznowić kurs po utracie miejsca na dysku.
Zależności S24 — B-514, B-320. Start po potwierdzeniu wszystkich zależności i decyzji przez lidera.
Brak DeliveryRecovery z B-320. Wstrzyknij błąd również podczas ponowienia.

## Zakres
Punkt odniesienia tylko do odczytu w game/Assets/_Project — `Core/DriveCheckpoint.cs`. Dostarcz osobny moduł i próbę. Wpięcie do wspólnego kodu prowadzi lider.
D102. PLN, stała cena paliwa z danych, nowe oferty po 3 opłaconych dostawach klienta, jedna firma na profil, raport o północy symulacji. Parametry w danych.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Core/SaveCommit.cs`
- `game/Assets/_Project/Core/SaveCommit.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave22SaveCommitTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave22SaveCommitTests.cs.meta`

## Odbiór
Na atrapach systemu plików przerwij zapis każdego członu i publikację indeksu. Po restarcie odczytaj ostatnią kompletną generację. Po odzyskaniu miejsca ponów bez podwójnej wypłaty.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g22-zapis-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g22-zapis-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-544 w docs/owner/BACKLOG-S24.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, bez importu świata, zmian ProjectSettings, Packages, asmdef, scen i prefabów. Zachowaj istniejące meta bez zmian. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g22-zapis-s25/WYNIKI.md. Bez push i scalania.
