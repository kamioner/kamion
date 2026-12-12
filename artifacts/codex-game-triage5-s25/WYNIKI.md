# TOP-15 gry · fala 5

Gałąź codex-game-triage5-s25, baza 51f25cb5c. Źródłem jest sekcja Backlog w docs/owner/BACKLOG-S21.md. Pierwszeństwo mają czytelne polecenia GPS, ciągłość jazdy i zachowanie zestawu. S oznacza lokalną zmianę lub próbę, M obejmuje kilka stanów albo integrację systemów.

| Lp. | ID | Karta i zakres plików | Rozmiar | Tryb |
|---:|---|---|:---:|---|
| 1 | B-233 | [Pełne polecenia głosowe GPS](zadania/glos-gps.md) | M | Wdrożenie |
| 2 | B-212 | [Doczytanie drogi za krótkim odcinkiem](zadania/wiadukt.md) | M | Po reprodukcji |
| 3 | B-213 | [Osobne zapory na dwóch wylotach](zadania/zapory.md) | M | Wdrożenie |
| 4 | B-079 | [Hamowanie na żwirze i kostce](zadania/opor.md) | M | Po reprodukcji |
| 5 | B-067 | [Kolor lamp przy zapadającym zmroku](zadania/klosze.md) | M | Po reprodukcji |
| 6 | B-180 | [Właściwe mapy materiałów kabiny](zadania/mapy-kabiny.md) | M | Wdrożenie |
| 7 | B-182 | [Ciągłość chmur po zawróceniu](zadania/chmury.md) | S | Po reprodukcji |
| 8 | B-025 | [Mniej identycznych aut dostawczych w rzędzie](zadania/dostawcze.md) | S | Wdrożenie |
| 9 | B-033 | [Ciągłe dojścia do drzwi na pochyłości](zadania/dojscia.md) | M | Wdrożenie |
| 10 | B-090 | [Stabilne okna na dalekiej panoramie](zadania/sylweta.md) | M | Po reprodukcji |
| 11 | B-089 | [Kontrast drogi na letnim horyzoncie](zadania/widzialnosc.md) | S | Po reprodukcji |
| 12 | B-215 | [Czytelny błąd skrótu przed menu](zadania/blad-startu.md) | S | Wdrożenie |
| 13 | B-169 | [Skróty wyłącznie do dostępnych regionów](zadania/skroty.md) | S | Wdrożenie |
| 14 | B-229 | [Jasna informacja o brakującym raporcie awarii](zadania/raport-awarii.md) | S | Wdrożenie |
| 15 | B-176 | [Poprawny licznik widocznych działek podczas jazdy](zadania/dzialki.md) | S | Wdrożenie |

## Kontrola wyboru

- Przed selekcją było 0 kart tej fali. Po selekcji jest 15, w tym 9 wdrożeń i 6 poprawek warunkowych. Dla tych ostatnich najpierw powtórz próbę na wspólnej bazie. Jeśli błąd nie wystąpi, wystarczy regresja z dowodem.
- Porównano numerowane tabele WYNIKI.md w artifacts/codex-game-triage-s25 i odpowiednikach triage2, triage3 i triage4. Wspólnych ID z 60 przydziałami jest 0. Pominięto decyzje właściciela, tile-* oraz B-179, bo check_export.py już porównuje kotwice z LOD0. B-025 i B-033 dotyczą wyłącznie wspólnych generatorów.
- 35 różnych ścieżek do edycji, 34 istniejące i 1 nowy test B-025. Żadna para kart nie współdzieli pliku kodu ani testów. STATUS.md prowadzi każdy w swoim worktree. B-176 pomaga mierzyć widoczność, nie daje bezpośredniego efektu graficznego. B-229 zachowuje zakres wykluczeń prywatnych danych.
- [Cztery bramki GIS](budzety.md) przeszły 77/77 w 75,01 s. Uruchomiono przez wgpy.cmd -m pytest -q na tests/gis/test_budget_0221.py, test_typology_0238.py, test_world_v31.py i test_hero_bridge.py z tego samego katalogu. Jeden pomiar wspólnej bazy. Zmiany dotyczą tylko STATUS.md, raportu, logu i zadania/*.md. Bez implementacji, Unity, build_world i nowych PNG. Brak pomiaru zmian obrazu lub wydajności.

## Następny krok lidera

Sprawdź git diff --stat 51f25cb5c codex-game-triage5-s25 i przypnij aktualną bazę wykonawcom. Rozdziel karty według wolnych miejsc. Po integracji B-212 z B-213 powtórz próbę z opóźnionym sąsiadem i dwoma wylotami. Po B-215 i B-169 uruchom skróty z rozpakowanego ZIP.
