# g22-slonce-s25 · B-538 · RouteSun

WSTRZYMANE · Szkic fali 22 · M (WORKING_VALUE). Cel gracza — Widzieć właściwy kierunek porannego światła po długiej trasie.
Zależności S24 — B-312, B-329. Start po potwierdzeniu wszystkich zależności i decyzji przez lidera.
Brak potwierdzenia B-329 po B-320. Porównaj wektory w jednej bazie świata.

## Zakres
Punkt odniesienia tylko do odczytu w game/Assets/_Project — `UI/CabDisplays/SolarClock.cs`. Dostarcz osobny moduł i próbę. Wpięcie do wspólnego kodu prowadzi lider.
Zachowaj zegar symulacji i osobno sprawdź pauzę.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/UI/CabDisplays/RouteSun.cs`
- `game/Assets/_Project/UI/CabDisplays/RouteSun.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave22RouteSunTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave22RouteSunTests.cs.meta`

## Odbiór
Unity. Porównaj dwa punkty globalne o różnych długościach geograficznych w tym samym czasie symulacji. Po rebase kierunek dla danego punktu pozostaje zgodny z obliczeniem bez przesunięcia. Porównaj przejazd wstecz.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g22-slonce-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g22-slonce-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-538 w docs/owner/BACKLOG-S24.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, bez importu świata, zmian ProjectSettings, Packages, asmdef, scen i prefabów. Zachowaj istniejące meta bez zmian. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g22-slonce-s25/WYNIKI.md. Bez push i scalania.
