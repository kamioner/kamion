# Wyniki codex-review-day29-s25

- Gałąź `codex-review-day29-s25`. Przegląd 19 scaleń w migawce `620d15cfb`.
- Wynik: **1 P1, 3 P2, 1 P3, 0 P0**. Szczegóły, lokalizacje i testy w `REVIEW.md`.
- P1: postbuild może przypisać dawną migawkę ODbL nowemu playerowi po ponownym użyciu katalogu wyjściowego.
- P2: reimport akceptuje stare pliki w katalogu docelowym, wznowienie #11 używa dawnego wyniku po zmianie danych playera, a fala 17 może zachować wcześniejszą trasę KNAV.
- P3: eksporter przyjmuje ucięty graf KRTG.
- GIS przed → po: **62/62 → 62/62**. Punkt odniesienia pochodzi z raportu `codex-review-fix-scripts-s25`. Bieżący wspólny przebieg GIS i dist dał 122/122, dodatkowy przebieg GIS 92/92.
- Liczby z reprodukcji: reimport 11 oczekiwanych plików → 13 w opublikowanym katalogu. Tykocin 1271 punktów trasy w KNAV → 1280 po ponownej generacji. Eksporter przyjął KRTG liczący 6 bajtów.
- Zmieniono `STATUS.md`, `REVIEW.md` i `artifacts/codex-review-day29-s25/WYNIKI.md`. Dowody: `pytest.txt`, `pytest-focused.txt`, `repro-pwsh.txt`, `repro-python.txt`, `knav-generator.txt`, `repro.ps1`, `repro.py`.
- Nie poprawiano kodu. Nie uruchamiano Unity, buildu, reimportu ani całego GIS. Visual QA High clear/overcast oraz pomiar GC w playerze pozostają `UNVERIFIED`. Nie było push ani merge.
- Następny krok lidera to `git show codex-review-day29-s25:REVIEW.md`, następnie nadanie P1 osobnej poprawki i sprawdzenie świeżości KNAV przed buildem #11.
