# B-133 · Kontrola kompletności materiałów w kopii

Proponowany test pozostałego zakresu. Pełny odbiór pozostaje osobny. Rozmiar S (WORKING_VALUE). Źródło w docs/owner/BACKLOG-S21.md, wiersz B-133. Punkt odniesienia `scripts/new-agent-worktree.ps1`.

## Zakres

Sprawdź istniejące kopiowanie PNG zestaw/tier i rectified na tymczasowym drzewie pod artifacts. Wyodrębnij operację kopiowania do testowalnej funkcji w tym samym skrypcie, bez uruchamiania jego głównego przebiegu. Nie twórz worktree.

## Dozwolony zapis

- `scripts/new-agent-worktree.ps1`
- `tests/scripts/test-g12-material-copy.ps1`

## Odbiór

Dwa zestawy z identyczną nazwą PNG w różnych tierach i plik rectified zachowują ścieżki i skróty. Brak opcjonalnego źródła jest jawny. Drugie wykonanie zachowuje wynik. Test nie dotyka repo głównego.

Uruchom na pierwszym planie.

```powershell
pwsh -NoProfile -File tests/scripts/test-g12-material-copy.ps1
```

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Bez importu świata, zmian ustawień, pakietów i asmdef. Sprawdź istniejące pokrycie przed dodaniem testu. Jeśli scenariusz już jest, wskaż test i wynik zamiast duplikować kod. Po każdym kroku STATUS.md i commit WIP. Wyniki przed i po oraz log w artifacts/codex-g12-kopie-s25/WYNIKI.md. Nie scalaj i nie pushuj.
