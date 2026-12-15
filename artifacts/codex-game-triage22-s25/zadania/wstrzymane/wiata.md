# g22-wiata-s25 · B-537 · RainShelter

WSTRZYMANE · Szkic fali 22 · M (WORKING_VALUE). Cel gracza — Wjechać pod dach stacji podczas ulewy.
Zależności S24 — B-311, B-330. Start po potwierdzeniu wszystkich zależności i decyzji przez lidera.
Brak potwierdzenia B-330 po B-320. Podczas postoju pod dachem zmień opad.

## Zakres
Punkt odniesienia tylko do odczytu w game/Assets/_Project — `Core/RainTransition.cs`. Dostarcz osobny moduł i próbę. Wpięcie do wspólnego kodu prowadzi lider.
Zachowaj zegar symulacji i osobno sprawdź pauzę.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Core/RainShelter.cs`
- `game/Assets/_Project/Core/RainShelter.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave22RainShelterTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave22RainShelterTests.cs.meta`

## Odbiór
Unity. Przesuń zestaw pod wiatę i z powrotem. Przednia szyba przestaje zbierać opad wcześniej niż tył naczepy, mokrość drogi pozostaje niezależna. Po wyjeździe wraca bieżące natężenie.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g22-wiata-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g22-wiata-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-537 w docs/owner/BACKLOG-S24.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, bez importu świata, zmian ProjectSettings, Packages, asmdef, scen i prefabów. Zachowaj istniejące meta bez zmian. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g22-wiata-s25/WYNIKI.md. Bez push i scalania.
