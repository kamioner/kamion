# B-142 · Paliwo przy pełnym odcięciu limitera

Gałąź `codex-g-paliwo-na-limiterze-s25`, baza `bdc76a220c6270f2b9350eff128a2486370025db`, implementacja `0eca312ee`.
Licznik pomija paliwo i powiązane dawkowanie AUS 32 przy pełnym odcięciu limitera, w ruchu, z przenoszącym napęd sprzęgłem i pracującym silnikiem powyżej obrotów jałowych, gdy solver potwierdza zerowe dawkowanie (`LastLoad == 0`).
Kod zmieniono w `CabDisplaySource.cs`, regresję dodano w `TurnSignalAndInstrumentTests.cs`. Model BSFC i solver pozostają w dotychczasowych wersjach. Ogólne odjęcie gazu wymaga osobnych danych.

| Stan | Współczynnik limitera | Przepływ przed → po [l/h] | Przyrost w 60 s przed → po [l] |
|---|---:|---:|---:|
| Pełne odcięcie, 90 km/h, bieg 12, sprzęgło 1 | 0 | 2,400000 → 0 | 0,040000 → 0 |
| Częściowa interwencja, 89 km/h, bieg 12 | 0,5 | 34,294155 → 34,294155 | 0,571569 → 0,571569 |
| Postój na jałowym | 1 | 2,400000 → 2,400000 | 0,040000 → 0,040000 |
| Wyłączony silnik | 1 | 0 → 0 | 0 → 0 |
| Jazda na luzie / z otwartym sprzęgłem | 0 | 2,400000 → 2,400000 | 0,040000 → 0,040000 |

Próba offline użyła jednego kroku rzeczywistego solvera i 60 kolejnych sekund próbkowania zamrożonego stanu w kodzie licznika. Liczby opisują model gry (`WORKING_VALUE`). [Baza](offline-before.log) · [Po zmianie](offline-after.log)
Cztery bramki budżetowe GIS przeszły. 77 testów, 197,09 s. [Log GIS](gis-budgets.log)
EditMode, Visual QA i smoke są w toku.
