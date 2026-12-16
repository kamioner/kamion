# g27-zjazdy-s25 · B-713 · Sprawdzić zgodność kierunków zjazdów z grafem trasy do Białegostoku

Fala 27 · M (WORKING_VALUE). Cel gracza — Sprawdź, czy można wjechać wskazanym zjazdem do miasta.
Start od da186130a lub potomka. Bez zależności od innych kart fali 26 i 27.
D104 · Audyt istniejącego grafu bez migracji KTL i bez domknięcia wsi, pól i lasów.

## Zakres
Tylko odczyt — `game/Assets/_Project/Core/Navigation/RouteGraph.cs`, `game/Assets/_Project/Core/Navigation/RoutePlanner.cs`, `game/Assets/_Project/UI/Resources/CabDisplay/Nav/bialystok-knyszynska_route.bytes`.
Wczytaj graf rejonu Knyszyńskiej. Wybierz osiągalny cel po stronie miasta i wlot z granicy grafu, zapisz ID i uzasadnij kierunek na podstawie współrzędnych. Sprawdź każdy manewr planera względem końców krawędzi, jednokierunkowości i zakazów skrętu.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/EditMode/Wave27B713Tests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave27B713Tests.cs.meta`

## Odbiór
Podaj liczbę sprawdzonych zjazdów i błędów oraz ID pierwszej rozbieżności. Jeśli brak zjazdu na pierwszej trasie, przeszukaj pozostałe wloty. Pusta próba nie zalicza testu. Odwrócenie jednokierunkowej krawędzi w kopii wyniku musi zostać wykryte.

Poczekaj na zwolnienie PHONE_RUN. Zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g27-zjazdy-s25`. Po udanym zajęciu wykonaj `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`, dołącz XML. Jeden proces Unity na projekt. Dla zmian wizualnych wykonaj visual-qa przed i po (High, clear i overcast), obejrzyj PNG. W finally zwolnij slot `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g27-zjazdy-s25`.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-713 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, parametry prób oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g27-zjazdy-s25/WYNIKI.md. Bez push i scalania.
