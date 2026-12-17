# B-1914 · Ocena zjazdu po zwrot kaucji

Baza e2bbd0c2d4 bez BACKLOG-S38.md. Zakres według karty. Wszystkie dane prób to WORKING_VALUE.

## Porównanie
Opłata 100 gr, dodatkowe 1 ml po 500 gr/l. Zwroty kolejno 102, 101, 100 gr.

| Deklaracja | Przed (CargoFit bez kwot) | Po (ten sam status) | Paliwo gr | Minimalny zwrot gr | Netto gr |
|---|---|---|---|---|---|
| null | Unknown | Unknown | — | — | — |
| None | Incompatible | Incompatible | — | — | — |
| Pallets | Compatible | Compatible | 1 | 101 | +1, 0, −1 |

Pół grosza za całe dodatkowe paliwo zaokrąglono w górę. Evaluate ocenia jeden punkt, bez kolekcji, ID i okien czasowych. Przy braku zgodności zwraca puste kwoty przed walidacją liczb. Dla Compatible zero jest dozwolone, wartości ujemne powodują ArgumentOutOfRangeException, przepełnienie kosztu lub sumy powoduje OverflowException. Cena pochodzi z wejścia. Wynik dla obu skórek bez księgowania i zmian UI.

## Odtworzenie
- `dotnet run --project artifacts/codex-g43-b1914-s25/proba` (SDK 10.0.404). MSBuild kopiuje CargoFit.cs i CrateDetourValue.cs do obj. Brak atrap silnika i zależności Unity. Log bazowy przed.log z e1d81b2b0, końcowy po.log. PASS 20/20, w tym 9 porównań, 4 granice, 4 ujemne wejścia i 3 przepełnienia.
- GIS przez wgpy.cmd, komenda w STATUS.md, budzet.log zawiera 77 passed in 71.58s.
- Unity i NUnit EditMode UNVERIFIED zgodnie z D107. Bez visual-qa i build_world. Lider uruchamia B1914Tests w zbiorczym odbiorze fali.

## Pliki
- game/Assets/_Project/Gameplay/CrateDetourValue.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1914Tests.cs i .meta
- artifacts/codex-g43-b1914-s25/ zawiera STATUS.md, WYNIKI.md, przed.log, po.log, budzet.log, proba/Program.cs i proba/proba.csproj
