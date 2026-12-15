# g22-szew-s25 · B-519 · RoadStage

WSTRZYMANE · Szkic fali 22 · L (WORKING_VALUE). Cel gracza — Widzieć drogę przed fasadami przy wolnym odczycie.
Zależności S24 — B-515–516. Start po potwierdzeniu wszystkich zależności i decyzji przez lidera.
Decyzja o podziale pakietów i odbiór KTL-18. D104 pozwala na prototyp. Nie zmieniaj formatu ani WorldStreamer.

## Zakres
Punkt odniesienia tylko do odczytu w game/Assets/_Project — `World/Runtime/Streaming/WorldStreamer.cs`. Dostarcz osobny moduł i próbę. Wpięcie do wspólnego kodu prowadzi lider.
D104. Makieta w pamięci, ADR 0235 i projekt ADR 0546 o kaflu semantycznym.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/World/Runtime/Streaming/RoadStage.cs`
- `game/Assets/_Project/World/Runtime/Streaming/RoadStage.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave22RoadStageTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave22RoadStageTests.cs.meta`

## Odbiór
Unity. Rozdziel na makiecie dane jezdni i bryły od detali. Wstrzymaj odczyt detali. Po sprawdzeniu ciągłości nawierzchni, kolizji i osłon otwórz przejazd, brak dowolnego warunku zatrzymuje otwarcie. Porównaj czas do przejazdu z odczytem całości.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g22-szew-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g22-szew-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-519 w docs/owner/BACKLOG-S24.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, bez importu świata, zmian ProjectSettings, Packages, asmdef, scen i prefabów. Zachowaj istniejące meta bez zmian. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g22-szew-s25/WYNIKI.md. Bez push i scalania.
