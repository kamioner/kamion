# g22-pas-s25 · B-530 · LaneDrop

WSTRZYMANE · Szkic fali 22 · L (WORKING_VALUE). Cel gracza — Nie zostać zepchniętym przy końcu pasa na S8.
Zależności S24 — AI-10–12, 15–16. Start po potwierdzeniu wszystkich zależności i decyzji przez lidera.
Brak TrafficPlayer i TrafficPass. Odwróć kolejność aktualizacji agentów.

## Zakres
Punkt odniesienia tylko do odczytu w game/Assets/_Project — `Gameplay/Traffic/TrafficProfiles.cs`. Dostarcz osobny moduł i próbę. Wpięcie do wspólnego kodu prowadzi lider.
D103. Tylko próby na scenach testowych według docs/design/RUCH-AI.md, bez pieszych i aut zaparkowanych.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/Traffic/LaneDrop.cs`
- `game/Assets/_Project/Gameplay/Traffic/LaneDrop.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave22LaneDropTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave22LaneDropTests.cs.meta`

## Odbiór
Unity. Na zanikającym pasie z dwoma autami i zestawem w sąsiednim korytarzu pierwszy agent czeka na pełną lukę, drugi nie przejmuje tej samej luki. Po otwarciu oba kończą przed zwężeniem.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g22-pas-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g22-pas-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-530 w docs/owner/BACKLOG-S24.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, bez importu świata, zmian ProjectSettings, Packages, asmdef, scen i prefabów. Zachowaj istniejące meta bez zmian. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g22-pas-s25/WYNIKI.md. Bez push i scalania.
