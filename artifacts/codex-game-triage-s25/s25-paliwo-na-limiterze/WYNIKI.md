# B-142 · Paliwo przy pełnym odcięciu limitera

Gałąź `codex-g-paliwo-na-limiterze-s25`, baza `bdc76a220c6270f2b9350eff128a2486370025db`, implementacja `0eca312ee`.
Licznik pomija paliwo i powiązane dawkowanie AUS 32 przy pełnym odcięciu limitera, w ruchu, z włączonym biegiem i sprzęgłem zdolnym przenieść moment i pracującym silnikiem powyżej obrotów jałowych, gdy solver potwierdza zerowe dawkowanie (`LastLoad == 0`).
Kod zmieniono w `CabDisplaySource.cs`, regresję dodano w `TurnSignalAndInstrumentTests.cs`. Model BSFC i solver pozostają w dotychczasowych wersjach. Ogólne odjęcie gazu wymaga osobnych danych.

| Stan | Współczynnik limitera | Przepływ przed → po [l/h] | Przyrost w 60 s przed → po [l] |
|---|---:|---:|---:|
| Pełne odcięcie, 90 km/h, bieg 12, sprzęgło 1 | 0 | 2,400000 → 0 | 0,040000 → 0 |
| Częściowa interwencja, 89 km/h, bieg 12 | 0,5 | 34,294155 → 34,294155 | 0,571569 → 0,571569 |
| Postój na jałowym | 1 | 2,400000 → 2,400000 | 0,040000 → 0,040000 |
| Wyłączony silnik | 1 | 0 → 0 | 0 → 0 |
| Jazda na luzie / z otwartym sprzęgłem | 0 | 2,400000 → 2,400000 | 0,040000 → 0,040000 |
| Odjęty gaz przy 88 km/h, bieg 12 | 1 | 2,400000 → 2,400000 | 0,040000 → 0,040000 |

Unity EditMode Win64 na bazie dał 25/26 (jedyna porażka przy pełnym odcięciu), a po zmianie 26/26. Każdy pomiar obejmował jeden krok solvera i 60 s próbkowania tego samego stanu. Liczby opisują model gry (`WORKING_VALUE`). [EditMode przed](editmode-before.log) · [EditMode po](editmode-after.log) · [Próba offline przed](offline-before.log) · [Próba offline po](offline-after.log)
Cztery bramki budżetowe GIS przeszły. 77 testów, 197,09 s. [Log GIS](gis-budgets.log)
Visual QA High clear/overcast przed i po, `DrivingLab`, `cab-dash`, 960×540, cztery razy `FAIL` przed renderem. Brakuje prefabu `Tractor4x2_TRAKT`, a `PlaceVehiclesForPreview` zgłasza `NullReferenceException`. [Przed clear](vqa-before-clear-unity.log) · [Przed overcast](vqa-before-overcast-unity.log) · [Po clear](vqa-after-clear-unity.log) · [Po overcast](vqa-after-overcast-unity.log)
Panel na testowym podwoziu przeszedł obie próby. W 500 próbkach oba przejazdy mają identyczne wartości prędkości, limitera, biegu, sprzęgła, obrotów i obciążenia. Pod pełnym odcięciem przez 1,12 s przyrost spadł z 0,000746667 l do 0 l (2,4 → 0 l/h). Oba obejrzane PNG po 0,50 s mają tryb dzienny, 91 km/h i M12. Średnia na panelu zmieniła się z 0,1 do 0,0 l/100 km. Niezależny przegląd dał PASS dla panelu. [Kadr przed](smoke-before/limiter-cluster.png) · [Kadr po](smoke-after/limiter-cluster.png) · [Porównanie telemetrii](smoke-comparison.log)
Liderowi pozostaje odbiór rzeczywistej kabiny (`UNVERIFIED`). Uzupełnić import prefabów TRAKT, powtórzyć High clear i overcast na `cab-dash` oraz wykonać przejazd w playerze z `-telemetry 1 -cam cab` i próbkami `speed_limiter_factor=0`. Zlecenie dotyczy licznika i nie wymaga regeneracji kafli.
