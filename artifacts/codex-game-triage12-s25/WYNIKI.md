# Fala 12 · codex-game-triage12-s25

Baza 677ac1b29, karty 27bf34ba2. W BACKLOG-S21 jest 253 ID. Z numerowanych tabel WYNIKI.md fal 1–11 wykluczono 165 różnych ID, zostało 88 przed sprawdzeniem stanu. Pominięto decyzje właściciela, tile-*, odroczony ruch AI i odbiory zależne od regionów.

**Nie potwierdzono 15 otwartych wdrożeń.** Do zlecenia wprost kwalifikuje się B-139. Karty 2–9 proponują automatyzację części pozostałych kontroli. Karty 10–15 to rezerwa dla zamkniętych tematów, poza limitem otwartych pozycji. Nie potwierdzono nowej luki w zachowaniu gry dla tych testów. Nie liczyć ich jako ponownego otwarcia. Dla B-062/063/069/077/078/100 wyniki laboratoryjne nie zamykają odbioru playera. B-133 ma już kod kopiowania, B-111 ograniczono do danych syntetycznych.

| Nr | ID | Karta | S/M (WORKING_VALUE) | Zakres |
|---:|---|---|:---:|---|
| 1 | B-139 | [Kontrakt nadpisań zieleni](zadania/nadpisania.md) | S | otwarte |
| 2 | B-062 | [Przesłony luster IV–VI](zadania/lustra.md) | M | uzupełnienie |
| 3 | B-069 | [Pozycja oka po powrocie do kabiny](zadania/oko.md) | S | uzupełnienie |
| 4 | B-077 | [Kontakt zestawu w laboratorium](zadania/kontakt.md) | M | uzupełnienie |
| 5 | B-078 | [Pomiar szarpnięcia przy zmianie biegu](zadania/szarpniecie.md) | M | uzupełnienie |
| 6 | B-063 | [Migotanie klosza podczas oddalania](zadania/klosze.md) | M | uzupełnienie |
| 7 | B-100 | [Koszt części krawędzi w obie strony](zadania/trasa.md) | S | uzupełnienie |
| 8 | B-133 | [Kontrola kompletności materiałów w kopii](zadania/kopie.md) | S | uzupełnienie |
| 9 | B-111 | [Wykrywanie niepełnego zestawu kadrów](zadania/dowody.md) | S | uzupełnienie |
| 10 | B-071 | [Powtarzalność cofania na rampie](zadania/cofanie.md) | S | rezerwa |
| 11 | B-072 | [Symetria ogranicznika przegubu](zadania/przegub.md) | S | rezerwa |
| 12 | B-073 | [Bilans nacisków po zmianie ładunku](zadania/naciski.md) | S | rezerwa |
| 13 | B-095 | [Oktawa przy różnych fazach silnika](zadania/oktawa.md) | S | rezerwa |
| 14 | B-064 | [Powrót do pozycyjnych po hamowaniu](zadania/stop.md) | S | rezerwa |
| 15 | B-105 | [Kontrola czułości pomiaru HUD nawigacji](zadania/alokacje.md) | S | rezerwa |

## Czekają na reimport

Poza przydziałem pozostają wskazane przez lidera B-010, B-011, B-013, B-014, B-026, B-043, B-044, B-052 i B-055. B-002 i B-015 mają w tabeli status oczekiwania na redo. B-140 wymaga potwierdzenia publikacji. Stan importu u lidera UNVERIFIED.

## Kontrola i przekazanie

Karty 0 → 15 (11 S, 4 M). Sprawdzono 15 ścieżek odniesienia, 23 unikalne ścieżki zapisu, 0 kolizji w 105 parach, 0 powtórek z fal 1–11. STATUS.md osobno na każdej gałęzi. Zmieniono tylko STATUS.md oraz pliki tego pakietu. Bez implementacji, Unity i VQA. Testy przyszłych kart nie były uruchamiane.

[Log budżetów](budzety.log) · wgpy.cmd -m pytest -q dla test_budget_0221, test_typology_0238, test_world_v31 i test_hero_bridge w tests/gis. **76 zaliczonych, 1 błąd** w test_base_m_is_the_measured_median (wiersz 524). Mediana 1,37 m wobec BASE_M 1,50 m, różnica 0,13 m przy wymaganiu poniżej 0,10 m. Brak zmian w tests i tools względem bazy. Nie korygowano generatora ani tolerancji.

Lider może sprawdzić pakiet poleceniem `git diff --stat 677ac1b29 codex-game-triage12-s25`, zlecić B-139 i uzupełnić backlog o świeże błędy z jazdy przed obsadzeniem pozostałych miejsc. Oddzielnie sprawdzić próbę danych typologii.
