# Fala 14 · codex-game-triage14-s25

**Nie potwierdzono żadnego nowego otwartego wdrożenia do wysłania.** Po fast-forward do c66324cee w BACKLOG-S21 zostało 253 − 195 = 58 ID. Wykluczono po 15 różnych ID z numerowanych tabel WYNIKI.md fal 1–13. [Pełna pozostała pula](pula.txt) zawiera historyczne statusy, po jednym wierszu na ID.

B-065/070/076 są zrobione. B-160/219 odebrano offline. B-040/075/084/097/112 zależą od właściciela lub prób mobilnych. B-117 wymaga nagrania po integracji. B-186/187 odracza D101. B-120/121 dotyczą źródeł i PR, B-123 zdjęć. Wbrew starszym wpisom B-124 i B-130 mają scalenia e601b221d i 21d7cc34e. B-171/173 i B-235–238 mają już poprawki opisane w raporcie fali 13. B-227 ma obsługę FILE_BUILD. Pominięto tile-*.

## Czekają na reimport

Według filtra lidera B-010, B-011, B-013, B-014, B-026, B-043, B-044, B-052 i B-055. W pozostałej puli B-002 i B-015 wymagają redo według backlogu. Osobno B-140 czeka na publikację. Aktualny stan importów UNVERIFIED.

## Rezerwa do rozważenia

Poniższe ID określają temat zamkniętego wpisu. Każda propozycja dotyczy napisania testu. Unikalność scenariuszy względem obecnego pokrycia UNVERIFIED. Priorytet mają pierwsze cztery. Rozmiary WORKING_VALUE.

| Nr | ID | Karta | Rozmiar |
|---:|---|---|:---:|
| 1 | B-219 | [Ostrzeżenie po zmianie pojazdu](zadania/postojowy.md) | M |
| 2 | B-160 | [Przywrócenie sterowania po restarcie](zadania/przypisania.md) | M |
| 3 | B-076 | [Lusterka przy zwężaniu okna](zadania/lustra.md) | S |
| 4 | B-070 | [Dobór biegu na podjeździe](zadania/ruszanie.md) | S |
| 5 | B-065 | [Neutralne nazwy danych skrzyni](zadania/skrzynia.md) | S |
| 6 | B-003 | [Powtórzone wyjazdy na granicy](zadania/zapory.md) | M |
| 7 | B-091 | [Widoczność dominant przy granicy zasięgu](zadania/kominy.md) | S |
| 8 | B-012 | [Kontrola rytmu oznakowania](zadania/linie.md) | S |
| 9 | B-029 | [Podpory obok równoległych jezdni](zadania/podpory.md) | M |
| 10 | B-004 | [Drzewo przy dwóch jezdniach](zadania/drzewa.md) | S |
| 11 | B-227 | [Rozdzielenie logów po aktualizacji](zadania/logi.md) | S |
| 12 | B-171 | [Ponowienie publikacji paczki lokalnej](zadania/paczka.md) | M |
| 13 | B-173 | [Kolizja nazwy w paczce Windows](zadania/nazwy.md) | S |
| 14 | B-237 | [Porównywalność pomiarów światła](zadania/trend.md) | S |
| 15 | B-238 | [Pusta atrybucja w migawce](zadania/zrodla.md) | S |

## Dowody i przekazanie

Karty 0 → 15 (10 S, 5 M). Sprawdzono 15 istniejących ścieżek odniesienia, 15 różnych nowych plików testowych i brak powtórzeń ID z wcześniejszych fal. Do pięciu testów Unity dochodzą własne .meta. STATUS.md osobno na gałęziach.

[Budżety](budzety.log) 77/77 w 135,98 s. Polecenie `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

Zmiany obejmują STATUS.md, raport, pulę, log i karty. Bez implementacji, uruchamiania przyszłych testów, Unity i VQA. Obraz gry bez zmian.

Lider może przejrzeć `git diff --stat c66324cee codex-game-triage14-s25`. Przed kolejną falą wdrożeń uzupełnić BACKLOG-S21 o odtwarzalne usterki z bieżącego buildu. Nie liczyć rezerwy jako otwartych błędów.
