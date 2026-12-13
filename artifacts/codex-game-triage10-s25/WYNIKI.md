# TOP-15 gry · fala 10 · codex-game-triage10-s25
Baza 8fd142d30, commit kart 6bd81e5bc. [Backlog](../../docs/owner/BACKLOG-S21.md) obejmuje 253 ID. Po wykluczeniu 135 różnych ID z numerowanych tabel WYNIKI.md fal 1–9 pozostało 118 do oceny. Karty 0 → 15, 7 S i 8 M (WORKING_VALUE). W 105 parach brak wspólnych plików zapisu. 13 ścieżek istnieje, 28 to planowane testy i ich meta. STATUS.md osobno na każdej gałęzi.
Otwarte są etapy integracji. Brakuje 15 potwierdzonych luk wdrożeniowych. Pozycje 1–3 i 8 mają wyniki offline, pozostałe wymagają potwierdzenia aktualnego importu. Ostatnie pięć obejmuje wyłącznie regresje. Pominięto decyzje właściciela, w tym odsłuch OD-043, oraz prace tile-* i generatory.
| Nr | ID | Karta i pliki zapisu | Rozmiar | Zakres |
|---:|---|---|:---:|---|
| 1 | B-248 | [Kontrolka po odzysku ciśnienia](zadania/powietrze.md) | M | Integracja |
| 2 | B-159 | [Jak znaleźć przewóz na pełnej mapie](zadania/przewoz.md) | S | Integracja |
| 3 | B-179 | [Położenie kierownicy i oka kierowcy](zadania/kabina.md) | M | Integracja |
| 4 | B-026 | [Zieleń tablic z miejsca kierowcy](zadania/drogowskaz.md) | S | Korekta po reprodukcji |
| 5 | B-052 | [Linia drzew przy drodze na Krywlany](zadania/las.md) | M | Korekta po reprodukcji |
| 6 | B-019 | [Żywopłoty przy domach](zadania/zywoplot.md) | M | Korekta po reprodukcji |
| 7 | B-010 | [Podpory młodych drzew na alei](zadania/aleja.md) | S | Korekta po reprodukcji |
| 8 | B-251 | [Pomiar płynności rzeczywistej jazdy](zadania/przejazd.md) | M | Pomiar PC |
| 9 | B-011 | [Dachy domów przy trasie](zadania/dachy.md) | M | Korekta po reprodukcji |
| 10 | B-013 | [Pasma elewacji przy Andersa](zadania/pasma.md) | M | Korekta po reprodukcji |
| 11 | B-014 | [Sylweta dachu przy Andersa](zadania/maszt.md) | S | Regresja po imporcie |
| 12 | B-043 | [Szyby i fugi hali przy Kuronia](zadania/fugi.md) | S | Regresja po imporcie |
| 13 | B-044 | [Hala widziana od strony drogi](zadania/hala.md) | S | Regresja po imporcie |
| 14 | B-056 | [Wejście przy Kuronia 2](zadania/wejscie.md) | S | Regresja po imporcie |
| 15 | B-055 | [Pas lotniska na granicy scen](zadania/lotnisko.md) | M | Regresja po imporcie |

Zmieniono STATUS.md, zadania/*.md, WYNIKI.md i [budzety.txt](budzety.txt). Bez implementacji, Unity i PNG. Efekty w grze UNVERIFIED. GIS 76/77. test_typology_0238.py:524 wykazał medianę 1,37 m dla 57 969 rekordów przy BASE_M 1,50 m. Różnica 0,13 m przekracza próg 0,10 m. Dane i testy bez zmian.
Liderze, sprawdź `git diff --stat 8fd142d30 codex-game-triage10-s25`. Zacznij od 1–3 i 8 na Win64. Przed pozostałymi przydziałami potwierdź wersje importów. Osobno sprawdź `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_typology_0238.py::test_base_m_is_the_measured_median`.
