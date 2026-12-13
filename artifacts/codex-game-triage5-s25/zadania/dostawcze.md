# B-025 · Mniej identycznych aut dostawczych w rzędzie

S · Wdrożenie · codex-g5-dostawcze-s25

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* oraz wiersz B-025 w docs/owner/BACKLOG-S21.md wraz z odsyłaczami.

W generatorze parkingu ogranicz sąsiednie powtórki tej samej wersji vana. Użyj istniejących wariantów i stabilnego klucza rzędu. Zachowaj udział vanów, pozycje i orientacje. Pracuj na syntetycznych rzędach poza zadaniami tile-*.

## Pliki do zmiany

- `tools/worldgen/streetscape/life.py`
- `tests/gis/test_van_rows_b025.py` (nowy)

## Kryterium odbioru

Nowy test porównuje liczbę identycznych sąsiednich par przed i po na powtarzalnym przykładzie z duplikatami. Ma spaść bez regularnego cyklu kolorów. Dwie generacje dają identyczny wynik. Pokaż widok z kabiny.

## Dowody

Pracuj we własnym worktree na pierwszym planie. Po kroku commit WIP i wpis do STATUS.md. Raport z SHA, komendami, liczbami przed i po oraz ograniczeniami zapisz w artifacts/codex-g5-dostawcze-s25/WYNIKI.md. Niepewne wyniki oznacz UNVERIFIED. Python dla pytest i generatorów tylko przez wgpy.cmd. Bez zmian ustawień projektu, pakietów, asmdef, danych współdzielonych i kafli tile-*.
Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g5-dostawcze-s25. Zwolnij przez -Release z tym samym Pool i Owner. Przy zmianie obrazu wykonaj visual-qa High clear i overcast przed i po z tej samej kamery, obejrzyj PNG. Zachowaj zielone bramki GIS.
