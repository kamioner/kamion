# g22-awaria-s25 · B-532 · Breakdown

WSTRZYMANE · Szkic fali 22 · L (WORKING_VALUE). Cel gracza — Zachować odstęp od auta unieruchomionego za zakrętem.
Zależności S24 — AI-14–15, 23–24. Start po potwierdzeniu wszystkich zależności i decyzji przez lidera.
Decyzja o awariach oraz brak TrafficSnapshot i TrafficScenario. Porównaj zajętość w tym samym takcie z restartem i bez.

## Zakres
Punkt odniesienia tylko do odczytu w game/Assets/_Project — `Gameplay/Traffic/TrafficTick.cs`. Dostarcz osobny moduł i próbę. Wpięcie do wspólnego kodu prowadzi lider.
D103. Tylko próby na scenach testowych według docs/design/RUCH-AI.md, bez pieszych i aut zaparkowanych.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/Traffic/Breakdown.cs`
- `game/Assets/_Project/Gameplay/Traffic/Breakdown.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave22BreakdownTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave22BreakdownTests.cs.meta`

## Odbiór
Unity. Wymuś usterkę aktywnego agenta, oznacz awaryjnymi i zachowaj zajętość pasa. Po wznowieniu z migawki nadjeżdżający agent nadal hamuje. Usunięcie usterki odblokowuje ruch.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g22-awaria-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g22-awaria-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-532 w docs/owner/BACKLOG-S24.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, bez importu świata, zmian ProjectSettings, Packages, asmdef, scen i prefabów. Zachowaj istniejące meta bez zmian. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g22-awaria-s25/WYNIKI.md. Bez push i scalania.
