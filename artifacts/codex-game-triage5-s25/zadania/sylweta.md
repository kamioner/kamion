# B-090 · Stabilne okna na dalekiej panoramie

M · Po reprodukcji · codex-g5-sylweta-s25

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* oraz wiersz B-090 w docs/owner/BACKLOG-S21.md wraz z odsyłaczami.

Sprawdź wariant _FAR_FACADE w playerze D3D11 według ADR 0141. Przy X8000 lub migotaniu usuń przyczynę w obliczeniu głębi lub emisji. Zachowaj obecną odległość odcięcia kamery.

## Pliki do zmiany

- `game/Assets/_Project/Rendering/Shaders/WorldSurface.shader`
- `game/Assets/_Project/Tests/EditMode/WorldEdgeClosureSkylineTests.cs`

## Kryterium odbioru

Dołącz log kompilacji, przejazd nocny i porównanie nieruchomej kamery po odwróceniu kolejności rysowania. Brak X8000 i różnic kolejności w masce sylwety. Bliższe budynki zasłaniają okna.

Jeśli próba przechodzi na bazie, utrwal ją jako regresję i dołącz ślad. Nie zmieniaj zachowania bez wykazanego błędu.

## Dowody

Pracuj we własnym worktree na pierwszym planie. Po kroku commit WIP i wpis do STATUS.md. Raport z SHA, komendami, liczbami przed i po oraz ograniczeniami zapisz w artifacts/codex-g5-sylweta-s25/WYNIKI.md. Niepewne wyniki oznacz UNVERIFIED. Python dla pytest i generatorów tylko przez wgpy.cmd. Bez zmian ustawień projektu, pakietów, asmdef, danych współdzielonych i kafli tile-*.
Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g5-sylweta-s25. Zwolnij przez -Release z tym samym Pool i Owner. Przy zmianie obrazu wykonaj visual-qa High clear i overcast przed i po z tej samej kamery, obejrzyj PNG. Zachowaj zielone bramki GIS.
