# g22-glos-s25 · B-533 · BlindSpotPass

WSTRZYMANE · Szkic fali 22 · M (WORKING_VALUE). Cel gracza — Usłyszeć zbliżający się pojazd w martwym polu podczas zmiany pasa.
Zależności S24 — AI-16, 20, 25, B-439. Start po potwierdzeniu wszystkich zależności i decyzji przez lidera.
Brak TrafficPass, TrafficPool i TrafficMetrics. Porównaj RMS obu kanałów w równych oknach.

## Zakres
Punkt odniesienia tylko do odczytu w game/Assets/_Project — `Audio/AmbientAudio.cs`. Dostarcz osobny moduł i próbę. Wpięcie do wspólnego kodu prowadzi lider.
D103. Tylko próby na scenach testowych według docs/design/RUCH-AI.md, bez pieszych i aut zaparkowanych.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Audio/BlindSpotPass.cs`
- `game/Assets/_Project/Audio/BlindSpotPass.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave22BlindSpotPassTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave22BlindSpotPassTests.cs.meta`

## Odbiór
Unity. Dla pojazdu za kabiną przeprowadź zmianę strony. Porównaj energię kanałów przed i po, zachowaj fazę przy zmianie źródła z puli i usuń głos po wycofaniu agenta. Zmierz koszt dla limitu głosów.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g22-glos-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g22-glos-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-533 w docs/owner/BACKLOG-S24.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, bez importu świata, zmian ProjectSettings, Packages, asmdef, scen i prefabów. Zachowaj istniejące meta bez zmian. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g22-glos-s25/WYNIKI.md. Bez push i scalania.
