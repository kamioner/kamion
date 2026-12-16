# B-1504 — wynik offline

Baza febbc8e81, zakres z karty (brak BACKLOG-S34). Korekta poprawiła położenie środka, pogorszyła kąt i spowodowała utratę dopasowania.

## Odtworzenie

`dotnet run --project artifacts/codex-g39-b1504-s25/proba`

SDK 10.0.404, C# 9. Projekt proba/proba.csproj kopiuje DockEnvelope.cs i DockApproachTrend.cs do obj przed kompilacją. proba/Program.cs uruchamia asercje. Bez atrap silnika, obie klasy korzystają tylko z System.

## Wyniki WORKING_VALUE

Wejścia (X, Z, yaw, szerokość, długość) w metrach i radianach od +Z ku +X. Rampa (0, 0, π−0,01, 4, 10), przed (0,5 m na osi X, Z=0, yaw=π−0,02, 2×8 m), po (0, 0, −π+0,29, 2, 8). Tolerancja 0,125 m na każdą krawędź. Dokładne wejścia w obu logach.

- [Baza](przed.log) zwróciła Fits True → False.
- [Po zmianie](po.log) te same Fits, odległość 0,5 → 0 m (Improved), bezwzględny błąd po normalizacji 0,01 → 0,30 rad (Worsened). Porównanie używa dokładnych wartości double, bez progu szumu.
- Narożnik na obu granicach tolerancji mieści się, 1 mm dalej już nie. Brak pozycji daje ArgumentNullException. Ujemna tolerancja, NaN kąta i zerowe wymiary dają ArgumentOutOfRangeException.

[Budżety](budzet.log) — 77 passed in 146.84s.

`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

## Pliki i odbiór

- game/Assets/_Project/Gameplay/DockApproachTrend.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1504Tests.cs i .meta
- artifacts/codex-g39-b1504-s25/ zawiera STATUS.md, WYNIKI.md, trzy logi oraz projekt i program próby wymienione powyżej.

Unity UNVERIFIED (D107). Lider uruchamia trzy testy B1504Tests przy zbiorczym odbiorze fali. Bez visual-qa i PNG. Wspólny wynik dla obu skórek, bez integracji widoków, zmian scen, profilu ani DockEnvelope.
