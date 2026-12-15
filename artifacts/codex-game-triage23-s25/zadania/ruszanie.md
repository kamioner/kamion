# g23-ruszanie-s25 · B-615 · Porównać kolejność ruszania przy różnych częstotliwościach renderowania

Fala 23 · M (WORKING_VALUE). Cel gracza — Sprawdzić, czy płynność obrazu zmienia kolejność ruszania.
Start od bf34e0957. Bez zależności od innych kart fali.
D103 · Tylko makieta testowa bez pieszych i aut zaparkowanych. Odtwórz izolowaną scenę jak w TrafficColumnTests. Wywołuj Step przed symulacją każdego FollowingController.Tick. Zapisz seed, kryteria detekcji i serię próbek do CSV.

## Zakres
Tylko odczyt względem game/Assets/_Project — `Gameplay/Traffic/TrafficColumn.cs`, `Gameplay/Traffic/TrafficBody.cs`, `Tests/PlayMode/TrafficColumnTests.cs`.
Z tego samego zatoru zwolnij lidera w tym samym ticku. Grupuj stałe kroki fizyki według różnych symulowanych czasów klatek, także z jedną długą klatką. Zachowaj resztę czasu. Próbkuj po każdym kroku, zapisz pierwszy trwały ruch według ID i grupuj remisy.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave23B615Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave23B615Tests.cs.meta`

## Odbiór
Przy równej liczbie ticków porównaj grupy i tick startu każdego pojazdu. Raportuj pierwszą różnicę lub brak ruchu. Kontrola z celowo przesuniętym wpisem musi wykryć rozbieżność. Podaj harmonogramy jako symulowane, bez deklaracji FPS playera.

Przed Unity sprawdź PHONE_RUN i poczekaj na zwolnienie blokady. Zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g23-ruszanie-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g23-ruszanie-s25`. Dołącz XML. Dla zmian wizualnych wykonaj visual-qa przed i po na High w clear i overcast i obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-615 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem. Dane syntetyczne oznacz WORKING_VALUE. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g23-ruszanie-s25/WYNIKI.md.
