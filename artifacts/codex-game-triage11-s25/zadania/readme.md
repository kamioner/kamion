# B-170 · Powtarzalny README paczki Windows

Zadanie `codex-g11-readme-s25` · S (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza ee6fe09be.

## Zakres
Usuń z domyślnego szablonu fragment spakowano {date}. Zachowaj identyfikatory wydania i instrukcję dla gracza. render_readme już przyjmuje parametr today.

Wyłączny zapis w repo poza własnym STATUS.md i raportem
- `dist/windows/README.txt.in`
- `tests/dist/test_g11_170.py` (nowy)

## Odbiór
Podaj dwie różne daty temu samemu planowi. Porównaj bajty README i ZIP z odrębnych katalogów tymczasowych. Zmiana wersji pozostaje widoczna.

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/dist/test_g11_170.py
```

Stosuj CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Pracuj tylko na przydzielonej gałęzi. Testuj na pierwszym planie, na danych tymczasowych, bez Unity, build_world, zapisu do Data i bez importów świata. Po każdym kroku dopisz do STATUS.md wynik i następną komendę, zrób commit WIP. Bez push i merge. W artifacts/codex-g11-readme-s25/WYNIKI.md podaj próbę przed i po, log, zmienione pliki i ograniczenia.
