# g15-brama-s25 · B-308 · Wjazd do firmy

Fala 15 · M (WORKING_VALUE). Bez zależności od innych kart i bez decyzji właściciela. Cel gracza — trafić do właściwego wjazdu magazynu w Białymstoku.

## Zakres
Punkt odniesienia w repozytorium `game/Assets/_Project/Gameplay/RegionCatalog.cs` (tylko odczyt).
Oddziel ID od nazwy wyświetlanej. Użyj danych w pamięci, bez edycji katalogu regionów.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/CompanyDirectory.cs`
- `game/Assets/_Project/Gameplay/CompanyDirectory.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave15CompanyDirectoryTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave15CompanyDirectoryTests.cs.meta`

## Odbiór
Utwórz wersjonowany katalog dwóch fikcyjnych firm z tym samym lokalnym numerem bramy. Klucz region, firma, brama wybiera właściwą pozycję globalną. Duplikat pełnego klucza zgłoś przed rozpoczęciem kursu.

Użyj izolowanej próby EditMode. Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g15-brama-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g15-brama-s25`. Dołącz XML i przypadki graniczne.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-308 w docs/owner/BACKLOG-S22.md (jeśli brakuje, pobierz treść od lidera). Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g15-brama-s25/WYNIKI.md. Bez push i scalania.
