# g22-mikser-s25 · B-540 · TrafficLevel

WSTRZYMANE · Szkic fali 22 · M (WORKING_VALUE). Cel gracza — Zapamiętać osobny poziom hałasu ruchu AI.
Zależności S24 — B-533, ustawienia PC. Start po potwierdzeniu wszystkich zależności i decyzji przez lidera.
Najpierw odbiór B-533. Odtwórz ten sam ślad audio dla obu ustawień.

## Zakres
Punkt odniesienia tylko do odczytu w game/Assets/_Project — `Core/AudioPreferences.cs`. Dostarcz osobny moduł i próbę. Wpięcie do wspólnego kodu prowadzi lider.
D103. Tylko próby na scenach testowych według docs/design/RUCH-AI.md, bez pieszych i aut zaparkowanych.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Core/TrafficLevel.cs`
- `game/Assets/_Project/Core/TrafficLevel.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave22TrafficLevelTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave22TrafficLevelTests.cs.meta`

## Odbiór
Przy dwóch wartościach porównaj poziom toru AI po wznowieniu. Zerowy wycisza ruch bez zmiany GPS i silnika gracza. Stary plik ustawień dziedziczy dotychczasowe brzmienie.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g22-mikser-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g22-mikser-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-540 w docs/owner/BACKLOG-S24.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, bez importu świata, zmian ProjectSettings, Packages, asmdef, scen i prefabów. Zachowaj istniejące meta bez zmian. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g22-mikser-s25/WYNIKI.md. Bez push i scalania.
