# g25-anulowanie-s25 · B-622 · Zmierzyć pamięć pozostającą po wielokrotnym porzuceniu generowania kafla

Fala 25 · M (WORKING_VALUE). Cel gracza — Sprawdź koszt nawrotów podczas ładowania.
Start od 625905a21. Bez zależności od innych kart fali.
D104 · Przeczytaj docs/adr/0546-kafel-runtime.md. Tylko prototyp, bez migracji i domykania regionów.

## Zakres
Tylko odczyt — `game/Assets/_Project/World/Runtime/Procedural/TileScheduler.cs`.
Po rozgrzewce powtarzaj Enqueue, Seal, Tick i Cancel przed publikacją oraz po częściowym podpięciu. Kontynuuj Tick aż Busy zgaśnie z limitem czasu. Odczekaj zniszczenie obiektów. Porównaj z pustą pętlą i pełnym ukończeniem z rozładunkiem.
Z PlayMode użyj refleksji dla typów TileLab z assembly TileLab. Brak typu to błąd. Zwolnij zasoby w finally.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave25B622Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave25B622Tests.cs.meta`

## Odbiór
CSV dla każdego cyklu z fazą, pamięcią przydzieloną i zarezerwowaną Profiler, liczbą własnych Mesh i obiektów po sprzątaniu. Pokaż trend i różnicę do tła. Pozostałe obiekty lub timeout to błąd. Pomiar edytora oznacz osobno od playera.
Dodaj test regresji. Jeśli wykryjesz defekt poza zakresem zapisu, zachowaj reprodukcję i XML w dowodach, zgłoś liderowi osobną poprawkę. Nie osłabiaj asercji.

Przed Unity poczekaj na zwolnienie PHONE_RUN. Zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g25-anulowanie-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. Dołącz XML. Dla prób wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG. W finally wykonaj `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g25-anulowanie-s25`.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-622 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, dane syntetyczne oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, scen, prefabów, Data/raw/derived i generated, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g25-anulowanie-s25/WYNIKI.md.
