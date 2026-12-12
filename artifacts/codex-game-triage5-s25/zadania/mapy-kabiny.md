# B-180 · Właściwe mapy materiałów kabiny

M · Wdrożenie · codex-g5-mapy-kabiny-s25

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* oraz wiersz B-180 w docs/owner/BACKLOG-S21.md wraz z odsyłaczami.

Uzupełnij kontrolę z docs/reports/visual/truck-A6/README.md. Wykryj zamianę treści dwóch zgodnych wymiarami map względem niezależnego wzorca źródłowego. Sprawdź wiązania AO i osadu w importerze przed nadpisaniem materiału.

## Pliki do zmiany

- `tools/blender/truck/interior/check_export.py`
- `tests/blender/test_cab_export.py`
- `game/Assets/_Project/Editor/Setup/TruckAssetBuilder.cs`

## Kryterium odbioru

Na kopii zamień zawartość PNG bez zmiany nazw. Błąd wskazuje role i nie niszczy poprawnego materiału. Oryginał przechodzi test. Dołącz zbliżenie deski w Unity oraz listę przypisanych map. Zachowaj kontrolę kotwic.

## Dowody

Pracuj we własnym worktree na pierwszym planie. Po kroku commit WIP i wpis do STATUS.md. Raport z SHA, komendami, liczbami przed i po oraz ograniczeniami zapisz w artifacts/codex-g5-mapy-kabiny-s25/WYNIKI.md. Niepewne wyniki oznacz UNVERIFIED. Python dla pytest i generatorów tylko przez wgpy.cmd. Bez zmian ustawień projektu, pakietów, asmdef, danych współdzielonych i kafli tile-*.
Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g5-mapy-kabiny-s25. Zwolnij przez -Release z tym samym Pool i Owner. Przy zmianie obrazu wykonaj visual-qa High clear i overcast przed i po z tej samej kamery, obejrzyj PNG. Zachowaj zielone bramki GIS.
