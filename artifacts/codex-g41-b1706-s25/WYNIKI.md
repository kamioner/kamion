# B-1706 · codex-g41-b1706-s25

Start 36f0a0379 zawiera bazę 56bd151e3. SDK 10.0.404, PASS.
Z katalogu worktree uruchom `dotnet run --project artifacts/codex-g41-b1706-s25/proba`.
MSBuild kopiuje rzeczywiste CargoFit.cs i ChillSensorSpread.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. Log bazowy [przed.log](przed.log) z 8a4324946, porównanie [po.log](po.log) z tymi samymi wejściami i asercjami.

## Porównanie
Dane próbne WORKING_VALUE, jedna komora, sekunda 10, tolerancja 5. Jednostka temperatury 0,1°C.
Dla każdego z czterech zestawów null daje Unknown, None daje Incompatible przed i po, bez pomiaru. CargoFit czyta tylko deklarację. Przy Refrigeration otrzymano poniższe wyniki.

| Odczyty | Przed | Po | Rozstęp | Przekroczenie |
|---|---|---|---:|---:|
| A=-2 | Compatible | InsufficientSensors | — | — |
| A=-2 A=3 | Compatible | InvalidInput | — | — |
| B=3 A=-2 | Compatible | A/B | 5 | 0 |
| z=4 b=-2 A=-2 Z=4 | Compatible | A/Z | 6 | 1 |

Asercje objęły też walidację, niezmienność wejścia, odwrócenie kolejności i pełny zakres int (rozstęp 4294967295, nadwyżka 2147483648 przy tolerancji int.MaxValue). Oba remisy rozstrzyga najmniejsze ID ordinal, więc przy równych temperaturach obie role przypadają tej samej sondzie. Wywołujący grupuje odczyty według komory i sekundy przed wywołaniem Evaluate.

## Pliki i odbiór
- game/Assets/_Project/Gameplay/ChillSensorSpread.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1706Tests.cs i .meta
- W tym katalogu STATUS.md, WYNIKI.md, przed.log, po.log, proba/Program.cs i proba/proba.csproj.

Oba GUID występują po jednym razie w game/Assets. Bez zmian UI, scen, profilu i CargoFit. Unity i 5 testów NUnit EditMode UNVERIFIED według D107. Lider uruchamia je zbiorczo przy odbiorze fali 41. Bez visual-qa i testów GIS w tej próbie czystego C#.
