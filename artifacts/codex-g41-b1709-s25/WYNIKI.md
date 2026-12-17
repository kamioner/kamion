# B-1709 · codex-g41-b1709-s25

Start 36f0a0379 zawiera 56bd151e3. CargoFit identyczny. Tylko własny worktree.

## Porównanie WORKING_VALUE
Okno [10,20) s, pasmo [20,80] w dziesiątych °C. Próbki [13,20) przy 85 oraz [10,13) przy 10.
Przed zmianą CargoFit przyjmował tylko deklarację i wymaganą cechę. Temperatury i czas nie wpływały na werdykt.

| Deklaracja | Przed (przed.log) | Po (po.log) | Zimno | Ciepło |
|---|---|---|---|---|
| null | Unknown | Unknown | brak | brak |
| None | Incompatible | Incompatible | brak | brak |
| Refrigeration | Compatible | Complete | 10 × 3 = 30 | 5 × 7 = 35 |

Jednostka sum to 0,1 °C·s. Osobna próba równych odchyleń dała 5 i 5. Model przycina próbki do okna i sortuje kopię. Zakłada nieujemny czas symulacji i dodatnie długości próbek. Nakładanie w oknie daje Invalid nawet przy luce. Sama luka daje Incomplete. Przepełnienie iloczynu lub sumy daje Overflow. Tylko Complete zawiera obie sumy.

## Weryfikacja
- `dotnet run --project artifacts/codex-g41-b1709-s25/proba` (SDK 10.0.404, C# 9). 22/22 PASS, powtórzenie zgodne z po.log, kod 0. MSBuild kopiuje CargoFit.cs i ChillExposureSum.cs do obj. Brak atrap silnika i zależności Unity. Bazę można odtworzyć z wersji próby 4197407e4.
- `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` — gis.log, 77 PASS, 87,42 s.
- Nowe pliki pod game/Assets/_Project to Gameplay/ChillExposureSum.cs i Tests/EditMode/B1709Tests.cs oraz ich .meta. Unikalność obu GUID sprawdzona w Assets.
- W tym katalogu zapisano STATUS.md, WYNIKI.md, przed.log, po.log, gis.log, proba/Program.cs i proba/proba.csproj.

Unity i 22 testy NUnit EditMode UNVERIFIED według D107. Bez zmian UI, scen, profilu i bez visual-qa lub buildu. Lider po zajęciu slotu uruchamia w odbiorze fali `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64` i sprawdza B1709Tests.
