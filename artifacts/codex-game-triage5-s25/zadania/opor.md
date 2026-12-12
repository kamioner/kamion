# B-079 · Hamowanie na żwirze i kostce

M · Po reprodukcji · codex-g5-opor-s25

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* oraz wiersz B-079 w docs/owner/BACKLOG-S21.md wraz z odsyłaczami.

Odtwórz w Win64 macierz z tests/physics/b079_grip.py. Sprawdź, czy kontakt na wyspie, kostce i trawie wybiera właściwą klasę. Popraw potwierdzony błąd mapowania. Zachowaj μ i Crr bez danych pomiarowych.

## Pliki do zmiany

- `game/Assets/_Project/Vehicle/Runtime/SurfaceTable.cs`
- `game/Assets/_Project/Vehicle/Runtime/GroundSurface.cs`
- `tests/physics/test_b079_grip.py`

## Kryterium odbioru

Dla tej samej masy i prędkości porównaj CSV z runnerem, podaj klasę pod kołem, drogę hamowania i wybieg. Dodaj asfalt jako kontrolę. Luki próbek dyskwalifikują przejazd. Stosuj istniejące pasma, opór wyspy pozostaje UNVERIFIED.

Jeśli próba przechodzi na bazie, utrwal ją jako regresję i dołącz ślad. Nie zmieniaj zachowania bez wykazanego błędu.

## Dowody

Pracuj we własnym worktree na pierwszym planie. Po kroku commit WIP i wpis do STATUS.md. Raport z SHA, komendami, liczbami przed i po oraz ograniczeniami zapisz w artifacts/codex-g5-opor-s25/WYNIKI.md. Niepewne wyniki oznacz UNVERIFIED. Python dla pytest i generatorów tylko przez wgpy.cmd. Bez zmian ustawień projektu, pakietów, asmdef, danych współdzielonych i kafli tile-*.
Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g5-opor-s25. Zwolnij przez -Release z tym samym Pool i Owner. Przy zmianie obrazu wykonaj visual-qa High clear i overcast przed i po z tej samej kamery, obejrzyj PNG. Zachowaj zielone bramki GIS.
