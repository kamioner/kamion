# TOP-15 gry · fala 9 · codex-game-triage9-s25

Baza 0bc2fcda2, karty a0d57534d. Z [253 ID](../../docs/owner/BACKLOG-S21.md) po odjęciu 120 różnych przydziałów z numerowanych tabel WYNIKI.md fal 1–8 zostały 133 do oceny. Wybrano 15 bez powtórek, decyzji właściciela i prac tile-*. Kart 0 → 15, 7 S i 8 M (WORKING_VALUE). W 105 parach brak wspólnych ścieżek zapisu. Z 26 ścieżek 18 istnieje, 8 to cztery nowe testy i ich pliki meta. STATUS.md osobno na każdej gałęzi.

| Nr | ID | Karta i zakres zapisu | Skala | Zadanie |
|---:|---|---|:---:|---|
| 1 | B-115 | [Rytm obrazu w lusterkach High](zadania/lustra.md) | M | Pomiar w edytorze |
| 2 | B-110 | [Światło na jezdni o zmierzchu](zadania/zmierzch.md) | M | A/B PC i warunkowa poprawka |
| 3 | B-113 | [Koszt widoku przez przednią szybę](zadania/szyba.md) | M | A/B PC i warunkowa poprawka |
| 4 | B-107 | [Przejścia modeli aut przy mijaniu](zadania/auta.md) | M | A/B PC i warunkowa poprawka |
| 5 | B-108 | [Migotanie cieni pod wiaduktem](zadania/wiadukt.md) | M | A/B PC i warunkowa poprawka |
| 6 | B-118 | [Odbicia na szybach mijanych aut](zadania/szklo-aut.md) | S | A/B PC i warunkowa poprawka |
| 7 | B-007 | [Wysokość oka kierowcy w porównaniach trasy](zadania/oko.md) | S | Win64 |
| 8 | B-047 | [Wjazd zestawem na Kuronia 3](zadania/wjazd.md) | M | Warunkowa poprawka po redo |
| 9 | B-057 | [Przejazd przez progi hal](zadania/progi.md) | M | PlayMode po redo |
| 10 | B-061 | [Dokąd prowadzą strzałki na Kuronia](zadania/strzalki.md) | S | PlayMode po redo |
| 11 | B-020 | [Przejście i azyl przy EC](zadania/azyl.md) | S | PlayMode po redo |
| 12 | B-027 | [Dwie strony znaku postoju](zadania/postoj.md) | S | Warunkowa poprawka po redo |
| 13 | B-008 | [Skrajnia pod wysięgnikami](zadania/sygnaly.md) | S | PlayMode po redo |
| 14 | B-017 | [Linia lasu widziana z kabiny](zadania/horyzont.md) | M | Warunkowa poprawka po redo |
| 15 | B-034 | [Widoczność serwisu przy drodze](zadania/serwis.md) | S | Warunkowa poprawka po redo |

Pierwsze sześć kart wydziela zakres PC z otwartych problemów wydajnościowych. D73 odracza próby mobilne. B-115 ma już opisaną redukcję limitu, dlatego sprawdzamy rytm odświeżania. B-007 dotyczy kamery kontrolnej. Ostatnie osiem pozycji ma status zrobione-czeka-na-redo. Otwarty jest etap integracji. Nie zlecać ponownie prac generatora. Zmiany obrazu tylko po reprodukcji. B-097 wymaga OD-043, B-159 ma już §2.7 instrukcji, B-179 porównuje kotwice między LOD, a B-248 ma obie próby odzyskania ciśnienia. Brak potwierdzonego wolnego wdrożenia audio, HUD lub przewozów.

Zmieniono STATUS.md, zadania/*.md, WYNIKI.md i [budzety.txt](budzety.txt). Bez implementacji, Unity i PNG. Efekty w grze UNVERIFIED. Na bazowych danych GIS 76/77, test_typology_0238.py:524 wykazał medianę 1,38 m dla 57 640 rekordów wobec BASE_M 1,50 m. Odchylenie 0,12 m przekracza próg 0,10 m. Nie zmieniano danych, testów ani parametrów.

Liderze, sprawdź `git diff --stat 0bc2fcda2 codex-game-triage9-s25`. Udostępnij wspólny build PC i wersje importów C i Dojlid przed przydziałem 8–15. Osobno zweryfikuj próbę budynków przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_typology_0238.py::test_base_m_is_the_measured_median`.
