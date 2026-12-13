# B-213 · Osobne zapory na dwóch wylotach

M · Wdrożenie · codex-g5-zapory-s25

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* oraz wiersz B-213 w docs/owner/BACKLOG-S21.md wraz z odsyłaczami.

WorldStreamer łączy gotowość maską strony. Sprawdź identyfikację przejazdu przed otwarciem. Użyj szwy.csv z Data/Plans/d67-etap9 i ADR 0235. Rozróżnij portal DK19 i way 305194000 na tej samej krawędzi na podstawie danych połączenia, bez stałych ID w grze.

## Pliki do zmiany

- `game/Assets/_Project/World/Runtime/Streaming/WorldStreamer.cs`
- `game/Assets/_Project/World/Runtime/Streaming/EdgeClosureRules.cs`
- `game/Assets/_Project/Tests/EditMode/EdgeClosureRulesTests.cs`

## Kryterium odbioru

Tabela obu zapór i koliderów dla braku sąsiada, ładowania, gotowości i wyładunku. Samo połączenie DK19 otwiera wyłącznie DK19. Brak identyfikacji zgłoś jako lukę danych. Sprawdź też dotychczasowy pojedynczy wylot.

## Dowody

Pracuj we własnym worktree na pierwszym planie. Po kroku commit WIP i wpis do STATUS.md. Raport z SHA, komendami, liczbami przed i po oraz ograniczeniami zapisz w artifacts/codex-g5-zapory-s25/WYNIKI.md. Niepewne wyniki oznacz UNVERIFIED. Python dla pytest i generatorów tylko przez wgpy.cmd. Bez zmian ustawień projektu, pakietów, asmdef, danych współdzielonych i kafli tile-*.
Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g5-zapory-s25. Zwolnij przez -Release z tym samym Pool i Owner. Przy zmianie obrazu wykonaj visual-qa High clear i overcast przed i po z tej samej kamery, obejrzyj PNG. Zachowaj zielone bramki GIS.
