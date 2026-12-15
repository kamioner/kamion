# g23-hamowanie-s25 · B-609 · Zmierzyć rozchodzenie się fali hamowania w kolumnie o mieszanej długości pojazdów

Fala 23 · M (WORKING_VALUE). Cel gracza — Sprawdzić, kiedy hamowanie dociera do ostatniego pojazdu.
Start od bf34e0957. Bez zależności od innych kart fali.
D103 · Tylko makieta testowa bez pieszych i aut zaparkowanych. Odtwórz izolowaną scenę jak w TrafficColumnTests. Wywołuj Step przed symulacją każdego FollowingController.Tick. Zapisz seed, kryteria detekcji i serię próbek do CSV.

## Zakres
Tylko odczyt względem game/Assets/_Project — `Gameplay/Traffic/TrafficColumn.cs`, `Gameplay/Traffic/TrafficBody.cs`, `Tests/PlayMode/TrafficColumnTests.cs`.
Po ustaleniu prędkości zatrzymaj lidera. Dla każdej długości nadwozia zanotuj pierwszy trwały spadek prędkości względem próby bez hamowania. Zapisz ID, długość, tick, zwłokę względem lidera w sekundach i minimum Gap do poprzednika.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave23B609Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave23B609Tests.cs.meta`

## Odbiór
Zamień kolejność krótkiego i długiego pojazdu. Sprawdź komplet reakcji, brak ujemnych odstępów i powtarzalność dla tego samego seeda. Brak reakcji oznacz jawnie. Kontrola bez hamowania nie wyzwala detektora.

Przed Unity sprawdź PHONE_RUN i poczekaj na zwolnienie blokady. Zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g23-hamowanie-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g23-hamowanie-s25`. Dołącz XML. Dla zmian wizualnych wykonaj visual-qa przed i po na High w clear i overcast i obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-609 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem. Dane syntetyczne oznacz WORKING_VALUE. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g23-hamowanie-s25/WYNIKI.md.
