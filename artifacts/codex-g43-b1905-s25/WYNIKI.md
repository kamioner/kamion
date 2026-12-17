# B-1905 · codex-g43-b1905-s25

Baza e2bbd0c2d4 bez S38. Zakres według karty. Wynik .NET PASS, Unity UNVERIFIED (D107).

## Próba WORKING_VALUE

`dotnet run --project artifacts/codex-g43-b1905-s25/proba` (SDK 10.0.404, C# 9).
Projekt przy kompilacji kopiuje CargoFit.cs i CrateSlotDemand.cs do obj. Brak atrap silnika i zależności Unity.
Pallets, limit 2, pojemność X 10 i Y 5. Partie a/X 4, A/X 6, A/Y 3, A/X 4.
Model bazowy to założenie porównawcze z osobnym zaokrąglaniem każdej partii. CargoFit sam ocenia tylko zgodność.

| Model | Miejsca | Wolne sztuki | Niedobór miejsc |
|---|---:|---:|---:|
| Osobne partie | 4 | 18 | 2 |
| Grupy | 3 | 8 | 1 |

Wolne sztuki w ostatnich miejscach grup A/X, A/Y, a/X wynoszą odpowiednio 0, 2, 6. Suma obejmuje cały wymagany załadunek.
Null i nieznana flaga dają Unknown, None daje Incompatible. Oba stany pozostawiają liczby puste.
Przy Compatible brak pojemności, niedodatnie partie lub limity typu i błędne ID powodują ArgumentException. Przepełnienie sum powoduje OverflowException.
Bez zmian UI, profilu i księgowania. Brak operacji czasowych i kwot. Bez Unity, builda i wizualizacji.

## Pliki i dowody

- game/Assets/_Project/Gameplay/CrateSlotDemand.cs oraz .meta
- game/Assets/_Project/Tests/EditMode/B1905Tests.cs oraz .meta
- W katalogu raportu STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj, [przed.log](przed.log), [po.log](po.log), [budzet.log](budzet.log).
- `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` — 77 PASS w 112,21 s.
- Lider po zajęciu slotu w ramach odbioru fali uruchamia `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64` i sprawdza B1905Tests.
