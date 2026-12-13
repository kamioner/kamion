# B-182 · Ciągłość chmur po zawróceniu

S · Po reprodukcji · codex-g5-chmury-s25

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* oraz wiersz B-182 w docs/owner/BACKLOG-S21.md wraz z odsyłaczami.

Sprawdź SetCloudTile w URP według ADR 0332. Wymuś powrót A–B–A w trakcie zaniku oraz drugie przesunięcie początku świata. Jeśli obraz przeskoczy, popraw przekazanie fazy i wagi do renderowania.

## Pliki do zmiany

- `game/Assets/_Project/Rendering/Runtime/Sky/EnvironmentLighting.cs`
- `game/Assets/_Project/Tests/EditMode/WorldStreamerHook0273Tests.cs`

## Kryterium odbioru

Zestaw klatki z wartościami CloudTilePhase i wynikiem tools/rendering/cloud-tile-runner/run.ps1. Faza zmienia się przy zerowej wadze, powrót przed odsłonięciem B zachowuje A, koniec ma wagę 1.

Jeśli próba przechodzi na bazie, utrwal ją jako regresję i dołącz ślad. Nie zmieniaj zachowania bez wykazanego błędu.

## Dowody

Pracuj we własnym worktree na pierwszym planie. Po kroku commit WIP i wpis do STATUS.md. Raport z SHA, komendami, liczbami przed i po oraz ograniczeniami zapisz w artifacts/codex-g5-chmury-s25/WYNIKI.md. Niepewne wyniki oznacz UNVERIFIED. Python dla pytest i generatorów tylko przez wgpy.cmd. Bez zmian ustawień projektu, pakietów, asmdef, danych współdzielonych i kafli tile-*.
Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g5-chmury-s25. Zwolnij przez -Release z tym samym Pool i Owner. Przy zmianie obrazu wykonaj visual-qa High clear i overcast przed i po z tej samej kamery, obejrzyj PNG. Zachowaj zielone bramki GIS.
