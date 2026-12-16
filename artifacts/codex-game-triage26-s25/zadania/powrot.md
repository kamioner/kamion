# g26-powrot-s25 · B-715 · Porównać punkt powrotu na trasę po zmianie wersji biblioteki

Fala 26 · M (WORKING_VALUE). Cel gracza — Wróć na ten sam pas po aktualizacji pakietu.
Start od 24702b62f lub potomka. Bez zależności od innych kart fali.
D104 · Eksperyment bez migracji kafli i zapisów. Obecny pipeline S/DK i miast zostaje, bez domknięcia wsi, pól i lasów. Czytaj docs/adr/0546-kafel-runtime.md.

## Zakres
Tylko odczyt — `game/Assets/_Project/World/Runtime/Procedural/TileSaveMap.cs`.
W samodzielnym projekcie konsolowym net10.0 dołącz oryginalny TileSaveMap.cs przez Compile Include, bez kopii algorytmu i bez Unity. Utwórz dwie wersje grafu z innymi hashami, numeracją i próbkowaniem. Porównaj Restore A→A, A→B i B→A. Zmianę biblioteki symuluj zmianą tożsamości pakietu, nie przypisuj API osobnego pola wersji modeli.

Do zapisu poza własnym STATUS.md i dowodami
- `tests/g26-b715/Probe.csproj`
- `tests/g26-b715/Program.cs`

## Odbiór
Wypisz status Exact/Migrated/SafeStart, stację w cm, różnicę pozycji w m i zgodność kierunku dla łuku i końca pasa. Kontroluj stację z proporcji długości. Odwrócenie kierunku i brak pasa mają dać bezpieczny start. Błąd asercji = niezerowy kod wyjścia.

Uruchom `dotnet run --project tests/g26-b715/Probe.csproj`. Dołącz stdout i kod wyjścia. Nie dodawaj bin ani obj.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-715 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, dane prób oznacz WORKING_VALUE. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g26-powrot-s25/WYNIKI.md. Bez push i scalania.
