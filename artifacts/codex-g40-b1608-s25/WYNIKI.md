# B-1608 · PASS offline

Gałąź codex-g40-b1608-s25, start d3589a9100 zawiera 56bd151e3. CargoFit identyczny w obu rewizjach.

## Próba WORKING_VALUE

Podłoga 2000 × 2000 mm. Paleta 400 kg od (0,750), szerokość 800 i głębokość 1000 mm.
Przed zmianą CargoFit znał tylko deklarację. W przed.log null daje Unknown, None daje Incompatible, Pallets daje Compatible. Geometria i limity nie należą do jego API.
Po zmianie pierwsze dwa wyniki mają puste obciążenia. Dla Pallets wynik po.log zachowuje 400 kg.

| Pas y w mm | Pokryta długość | Limit kg | Masa kg | Nadmiar kg |
|---|---:|---:|---:|---:|
| [0,1000) | 250 | 100 | 100 | 0 |
| [1000,2000) | 750 | 250 | 300 | 50 |

## Kontrakt i ograniczenia

Pasy zajmują pełną szerokość, więc w stosunku pól szerokość się skraca. Kolejność od tyłu, bez luk i nakładania. Jedna warstwa, styk dozwolony. Wejście w całkowitych mm i kg, masy dodatnie, limity nieujemne. Błędne dane po Compatible zgłaszają ArgumentException lub klasę pochodną.
Najcięższy pas według kg ma indeks 1 w próbie. Przy remisie wygrywa pierwszy, przy braku ładunku indeks wynosi -1.
Numerator/Denominator zachowują dokładną masę i służą do porównań. MassKg do prezentacji obcina po 9 miejscach, więc suma wyświetlanych ułamków może różnić się od dokładnej. Walidacja kolizji jest kwadratowa względem liczby palet. Brak pomiaru wydajności w grze.

## Pliki i odtworzenie

- game/Assets/_Project/Gameplay/PalletZoneLoad.cs oraz .cs.meta
- game/Assets/_Project/Tests/EditMode/B1608Tests.cs oraz .cs.meta
- artifacts/codex-g40-b1608-s25/ zawiera STATUS.md, WYNIKI.md, przed.log, po.log, budzet.log i proba/{Program.cs,proba.csproj}.

    dotnet run --project artifacts/codex-g40-b1608-s25/proba

SDK 10.0.404, C# 9. Projekt kopiuje rzeczywiste CargoFit.cs i PalletZoneLoad.cs do obj przed kompilacją. Bez atrap silnika i bez zależności Unity. Pięć grup PASS obejmuje też dokładne trzecie części, styk, luki, nakładanie i skrajne int. Bazę odtwarza wersja próby z f1a7e5654.

    cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

Budżety 77 PASS w 148,55 s. Brak zmian widoków, profilu i scen. Bez visual-qa. Unity UNVERIFIED według D107. Lider uruchamia Game.Tests.EditMode.B1608Tests przy zbiorczym odbiorze fali.
