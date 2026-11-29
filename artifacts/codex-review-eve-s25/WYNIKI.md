# Wyniki przeglądu codex-review-eve-s25

- **Zakres.** Dziewięć scaleń `main` z 29.11.2026 od 14:30 CET. Migawka `a9f793765`, baza porównania `aea1ed63d`, gałąź `codex-review-eve-s25`.
- **Wynik.** 2 × P2 w geometrii krawędzi DDR. 1 × P3 w walidacji KRTG eksportowanego do oferty ODbL. Bez P0 i P1. Scenariusze, linie i propozycje testów są w `REVIEW.md`.
- **Przed → po.** Syntetyczna DDR dla wszystkich trzech materiałów. Szczelina przy równoległym placu 0 → 0,160 m. Pokrycie wąskiej sąsiedniej nawierzchni przez obrzeże/skarpkę 0 → 0,430 m². Skarpa trawnika poza obrysem w próbce 12,197 → 0 m². Geometria krawędzi pięciu zwykłych materiałów identyczna.
- **Materiały.** Definicje obecne w manifestach zachowują pierwszeństwo przed katalogiem. Katalog uzupełnia brakujący `monument_notice`. Zgodność katalogu z generatorem potwierdził pytest. Zachowanie zaimportowanych `.mat` oceniono statycznie.
- **Testy.** 163/163 w 138,02 s przez `wgpy.cmd`, w tym bramki budżetowe 62/62. Reprodukcja potwierdza również zgodność kolejności hashowania C# i Python oraz odrzucenie starej migawki po zmianie danych playera.
- **Zmienione pliki.** `REVIEW.md`, `STATUS.md` i w tym katalogu `WYNIKI.md`, `repro.py`. Dowody obok raportu w worktree i w `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-review-eve-s25`. Logi `pytest.log`, `repro.log`.
- **Otwarte.** Bez poprawek kodu gry, uruchamiania Unity, builda, importu ani generacji świata. High clear/overcast, PNG, skalę występowania w kaflach i obraz z-fightingu oznaczono `UNVERIFIED`.
- **Dla lidera.** `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-review-eve-s25/repro.py` w worktree recenzji. Odtworzyć oba przypadki DDR przed odbiorem fali, a po poprawce sprawdzić High clear i overcast na sąsiadujących nawierzchniach. Sprawdzić import regionów z nadpisaniem materiału i z brakującym `monument_notice` według `REVIEW.md`.
