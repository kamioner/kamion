# Wyniki przeglądu fal 20–24

**Wstrzymać pełną kolejkę.** Przegląd wykazał 7 ustaleń P1, 6 P2 i 2 P3, bez P0. Szczegóły z lokalizacjami w kodzie są w [REVIEW.md](REVIEW.md).

- Fala 20 wymaga inwentarza `cache.csv` etapu 2 i gotowej kotwicy Wiadukt z etapu 1. Aktualny zasięg PRG nie mieści pierścieni 17/23 nowych kafli fali 21 i 21/21 fali 24. Fala 24 zależy też od gotowych kotwic etapu 3.
- Budowa po jednym kaflu rozdziela moment przygotowania danych obu stron szwu. Dwie fale mogą równocześnie zapisywać wspólne cache. Bramka trasy i eksport używają różnych algorytmów via, a próba syntetyczna potwierdziła fałszywy PASS korytarza.
- Przed i po przeglądzie 40 plików fal pozostało identycznych. Weryfikacja objęła 82 nowe kafle, 92 planowane przejścia kierunkowe, 35 skryptów poprawnych składniowo i 82/82 zgodne przypięcia SHA w dokumentach zakazów. Cztery wymagane zestawy GIS dały **63/63 PASS**. [Wyniki statyczne](statyczne.txt) · [Testy GIS](testy.txt)
- Zmieniono tylko `STATUS.md` oraz dodano `REVIEW.md`, `WYNIKI.md`, `statyczne.txt` i `testy.txt` w katalogu przeglądu. Bez uruchamiania Unity, `build_world`, visual QA i pobierania. Jakość szwów w gotowych scenach, kadry High clear/overcast i zużycie dysku całej kolejki pozostają `UNVERIFIED`.

**Następny krok lidera** — odczytać [REVIEW.md](REVIEW.md), uzupełnić wejścia etapów 2, 3 i 6 oraz zamknąć P1 przed startem pełnej kolejki. Gałąź przeglądu to `codex-review-waves-s25`. Zestaw zmian można odczytać poleceniem `git diff --stat 3eba42d45..codex-review-waves-s25`.
