# TOP-15 gry · fala 8 · codex-game-triage8-s25
Baza 120249e5a, commit kart 44b177c18. [Backlog](../../docs/owner/BACKLOG-S21.md) ma 253 ID. Po wykluczeniu 105 przydziałów z numerowanych tabel fal 1–7 pozostało 148 do oceny. Pominięto decyzje właściciela i tile-*. Kart 0 → 15, 8 S i 7 M (WORKING_VALUE). W 105 parach brak kolizji 31 ścieżek zapisu. STATUS.md osobno na gałąź.
Zmieniono STATUS.md, zadania/*.md, WYNIKI.md i [budzety.txt](budzety.txt). GIS 77/77. Bez implementacji, Unity i PNG. Efekty w grze UNVERIFIED. B-143 dotyczy prezentacji po próbach modelu, B-161 tylko zapisu. Brak wolnej pozycji audio poza decyzją właściciela. Przy wcześniejszych poprawkach wymagaj reprodukcji przed zmianą. Liderze, sprawdź `git diff --stat 120249e5a codex-game-triage8-s25`, udostępnij spójny build i migawki, powtórz B-220 po B-209 i B-032 po integracji.
| Nr | ID | Karta z zakresem zapisu | Rozmiar | Zakres |
|---:|---|---|:---:|---|
| 1 | B-143 | [Temperatura płynu i kontrolka w kabinie](zadania/temperatura.md) | S | HUD |
| 2 | B-161 | [Jedna wypłata za przyjęty kurs](zadania/rozliczenie.md) | M | Logika zapisu |
| 3 | B-209 | [Wjazd i cofanie z ładunkiem przy DK8](zadania/plac-dk8.md) | M | Dane zleceń |
| 4 | B-220 | [Pierwsza jazda z pełnej mapy na S8](zadania/start-s8.md) | S | Próba i poprawka GPS |
| 5 | B-087 | [Rozdzielenie świecących okien wieżowca Andersa](zadania/okna-noca.md) | M | Shader nocy |
| 6 | B-149 | [Płynny przejazd przez Starosielce i Jeżewo](zadania/plynnosc.md) | M | Optymalizacja po pomiarze |
| 7 | B-151 | [Prowadzenie po lewej krawędzi S8](zadania/szew-s8.md) | S | Geometria po pomiarze |
| 8 | B-103 | [Nazwy i numery słupków na trasie C](zadania/przystanki.md) | M | Dane UI |
| 9 | B-006 | [Czytelny wybór pasa na Putry](zadania/portal.md) | S | Dane znaków |
| 10 | B-021 | [Widoczność przez ekran akustyczny na 182011](zadania/ekran.md) | M | Materiał po reprodukcji |
| 11 | B-022 | [Czytelny spód wiaduktu na dojeździe](zadania/wiadukt.md) | S | Dane oświetlenia |
| 12 | B-058 | [Łańcuch przy chodniku bez migotania](zadania/lancuch.md) | S | LOD po reprodukcji |
| 13 | B-018 | [Świerk z bliska w bocznej szybie](zadania/swierk.md) | M | Shader roślinności |
| 14 | B-024 | [Czerwony pas i lico muru przy łącznicy](zadania/mur.md) | S | Materiał po reprodukcji |
| 15 | B-032 | [Rozpoznanie ronda i pierwszeństwa w trasie](zadania/rozpoznanie.md) | S | Odbiór integracyjny |
