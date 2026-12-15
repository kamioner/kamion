# g23-szarpanie-s25 · B-610 · Sprawdzić, czy seria krótkich zatrzymań wzmacnia szarpanie na końcu kolumny

Fala 23 · M (WORKING_VALUE). Cel gracza — Ustalić, czy koniec kolejki szarpie mocniej po serii postojów.
Start od bf34e0957. Bez zależności od innych kart fali.
D103 · Tylko makieta testowa bez pieszych i aut zaparkowanych. Odtwórz izolowaną scenę jak w TrafficColumnTests. Wywołuj Step przed symulacją każdego FollowingController.Tick. Zapisz seed, kryteria detekcji i serię próbek do CSV.

## Zakres
Tylko odczyt względem game/Assets/_Project — `Gameplay/Traffic/TrafficColumn.cs`, `Gameplay/Traffic/TrafficBody.cs`, `Tests/PlayMode/TrafficColumnTests.cs`.
Porównaj pojedynczy postój i serię impulsów stopLeader przy tym samym czasie obserwacji i sumie ticków zatrzymania. Z prędkości licz przyspieszenie i jego zmianę na sekundę w stałym kroku. Po rozgrzewce raportuj RMS i maksimum bezwzględne szarpnięcia w m/s³ dla czoła i końca.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave23B610Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave23B610Tests.cs.meta`

## Odbiór
Sprawdź analizator na stałej prędkości i znanym impulsie. Zapisz przebieg, różnicę RMS oraz iloraz tylko przy niezerowym mianowniku. Udokumentuj rzeczywisty kierunek zmiany bez wymuszania wzmocnienia.

Przed Unity sprawdź PHONE_RUN i poczekaj na zwolnienie blokady. Zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g23-szarpanie-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g23-szarpanie-s25`. Dołącz XML. Dla zmian wizualnych wykonaj visual-qa przed i po na High w clear i overcast i obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-610 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem. Dane syntetyczne oznacz WORKING_VALUE. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g23-szarpanie-s25/WYNIKI.md.
