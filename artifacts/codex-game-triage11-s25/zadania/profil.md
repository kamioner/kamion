# B-200 · Czas własny etapów generatora

Zadanie `codex-g11-profil-s25` · M (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza ee6fe09be.

## Zakres
Uzupełnij JSON o skip_far_field, relację rodzic–dziecko i czas własny obok łącznego. Zachowaj dotychczasowe klucze i odtwarzanie funkcji z ADR 0281.

Wyłączny zapis w repo poza własnym STATUS.md i raportem
- `tools/worldgen/qa/profile_build_world.py`
- `tools/worldgen/tests/test_g11_200.py` (nowy)

## Odbiór
Na sztucznym zegarze sprawdź zagnieżdżenie i powtórzone dziecko. Czas własny rodzica plus dzieci równa się czasowi łącznemu. Sprawdź obie flagi i sprzątanie po wyjątku bez wywołania build_world.

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tools/worldgen/tests/test_g11_200.py
```

Stosuj CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Pracuj tylko na przydzielonej gałęzi. Testuj na pierwszym planie, na danych tymczasowych, bez Unity, build_world, zapisu do Data i bez importów świata. Po każdym kroku dopisz do STATUS.md wynik i następną komendę, zrób commit WIP. Bez push i merge. W artifacts/codex-g11-profil-s25/WYNIKI.md podaj próbę przed i po, log, zmienione pliki i ograniczenia.
