# Wyniki codex-review-day28-s25

- Przegląd **49 scaleń** do `c028de959` na gałęzi `codex-review-day28-s25`. Raport zawiera **4 × P2 i 2 × P3** wraz z lokalizacjami i reprodukcjami lub testami. [REVIEW.md](REVIEW.md)
- Obowiązkowe bramki GIS **62/62 PASS** w 62,00 s. Zestaw celowany **92/92 PASS** w 66,26 s. Oba przebiegi zakończyły się kodem 0. [Bramki](pytest-gis.txt) · [Testy celowane](pytest-targeted.txt)
- Liczby z reprodukcji: `B-16[3.7]` daje **1** znak B‑16, `B-16[3,7]` daje **0**. Ramiona tej samej latarni mają **12/12** i **0/12** normalnych skierowanych na zewnątrz. Suchy przebieg pominął pierwszy pomiar z werdyktem `INVALID` i starą tożsamością buildu. [Próby GIS](repro-gis.txt) · [Próba wznowienia](repro-resume.txt)
- Zmieniono `STATUS.md` i zawartość katalogu raportu. Obejrzano archiwalne High clear i overcast z fali 15. Unity, regeneracja świata, nowy visual QA, pomiar buildu i odsłuch pozostały poza wykonaniem. [Arkusz PNG](archiwum-tykocin-high.png)
- Dla lidera przed buildem #11: sprawdzić wznowienie pomiarów i integralność ponownego importu. Raport w Git: `git show codex-review-day28-s25:artifacts/codex-review-day28-s25/REVIEW.md`.
