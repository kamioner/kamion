# Fala 13 · codex-game-triage13-s25

**Brak podstaw do wysłania 15 otwartych wdrożeń.** Baza 245f561b3. Z 253 ID w BACKLOG-S21 po odjęciu 180 unikalnych przydziałów z numerowanych tabel fal 1–12 zostały 73. Nie potwierdzono żadnego nowego wdrożenia bezpośrednio w grze po zastosowaniu filtrów. Poniżej 15 propozycji zastępczych. Nie liczyć ich jako otwartych usterek.

W pierwszej kolejności warto rozważyć B-131. W fetch_text_source błąd po ponowieniach trafia do logu, a zwracane entries i pseudo nie przekazują przyczyny braku zdjęć. Karty 2–5 automatyzują część kontroli historycznych materiałów. Aktualność dawnych braków UNVERIFIED. Karty 6–15 dotyczą obsłużonych tematów, wyłącznie jako rezerwa. Rozmiary S/M są WORKING_VALUE.

| Nr | ID | Karta | Rozmiar | Status |
|---:|---|---|:---:|---|
| 1 | B-131 | [Rozróżnienie awarii i pustego wyniku](zadania/zapytania.md) | S | propozycja narzędzia |
| 2 | B-125 | [Duplikaty zdjęć nawierzchni](zadania/kadry.md) | S | propozycja narzędzia |
| 3 | B-126 | [Bilans przyjętych referencji zabudowy](zadania/elewacje.md) | S | propozycja narzędzia |
| 4 | B-128 | [Spójność opisów lamp zestawu](zadania/lampy.md) | S | propozycja narzędzia |
| 5 | B-122 | [Identyfikacja wersji źródeł o lusterkach](zadania/lustra.md) | S | propozycja narzędzia |
| 6 | B-098 | [Koszt odświeżenia diagnostyki](zadania/hud.md) | M | rezerwa regresyjna |
| 7 | B-096 | [Wybrzmienie retardera](zadania/retarder.md) | M | rezerwa regresyjna |
| 8 | B-074 | [Pomiar drogi przy przekroczeniu progu](zadania/hamowanie.md) | M | rezerwa regresyjna |
| 9 | B-086 | [Ciągłość barwy przy horyzoncie](zadania/zmierzch.md) | S | rezerwa regresyjna |
| 10 | B-088 | [Powrót cieni po zmianie jakości](zadania/cienie.md) | S | rezerwa regresyjna |
| 11 | B-082 | [Pokrycie siatki przy zmianie skali](zadania/siatka.md) | S | rezerwa regresyjna |
| 12 | B-068 | [Stabilność powiązań placu](zadania/plac.md) | M | rezerwa regresyjna |
| 13 | B-081 | [Licznik wykonanych prób jazdy](zadania/raport.md) | S | rezerwa regresyjna |
| 14 | B-148 | [Uszkodzona próbka na brzegu okna](zadania/klatki.md) | S | rezerwa regresyjna |
| 15 | B-252 | [Brak danych o procesorze podczas przycięcia](zadania/przyciecia.md) | S | rezerwa regresyjna |

## Dlaczego kolejka jest krótsza

B-075, B-084, B-097 i B-112 wymagają właściciela lub odroczonych pomiarów. B-186/187 odracza D101. B-171/173 mają staging, odtwarzanie kopii i ochronę nazw w scripts/package-windows.py. B-235–238 mają poprawki w historii (202ebcf07, 4a0f01b12, 0e9cf999c). B-148 scalono w 2ce5f728f, a pacing_attribution.py dla B-252 rozróżnia brak odczytu od zera. Pominięto prace tile-*.

## Czekają na reimport

Według listy lidera B-010, B-011, B-013, B-014, B-026, B-043, B-044, B-052 i B-055. W pozostałej puli B-002 i B-015 czekają na redo według tabeli. B-140 czeka na publikację. Stan świata u lidera UNVERIFIED.

## Dowody i przekazanie

Karty 0 → 15, 11 S i 4 M. Sprawdzono 15 istniejących ścieżek odniesienia, 28 różnych ścieżek zapisu, 0 kolizji, 0 powtórek z fal 1–12. STATUS.md osobno na gałęziach. Zmiany tylko w STATUS.md i niniejszym katalogu. Bez implementacji, uruchamiania przyszłych testów kart, Unity i VQA. Nie zmieniono obrazu gry.

[Budżety](budzety.log) · 77/77 w 112,15 s. Polecenie `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

Lider może sprawdzić `git diff --stat 245f561b3 codex-game-triage13-s25`. Przed obsadzeniem 15 miejsc uzupełnić BACKLOG-S21 o nowe odtwarzalne błędy z jazdy.
