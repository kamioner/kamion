# B-1209 · codex-g36-b1209-s25

PASS offline. Start gałęzi a0ccf72ae zawiera 630693abc. EmptyMileage.cs identyczny w obu rewizjach. Zakres z karty w wiadomości, brak BACKLOG-S31.md.

## Próba WORKING_VALUE

`dotnet run --project artifacts/codex-g36-b1209-s25/proba`

SDK 10.0.404. Projekt proba/proba.csproj kopiuje rzeczywiste EmptyMileage.cs i EmptyShareBounds.cs do obj i kompiluje je z proba/Program.cs. Zależności tylko z System, bez atrap silnika. Log bazowy [przed.log](przed.log) z 1cae55e6b i [po.log](po.log) z 35098cd86. Asercje sprawdzają też niezmienność kilometrów.

| Wejście i odczyt przed (puste / załadowane / nieznane km) | Po (dolny–górny udział) |
|---|---|
| 2 / 6 / 2 | 20–40% |
| 0 / 0 / 0 | brak wyniku |
| 2 / 6 / 0 | 25–25% |
| 0 / 0 / 2 | 0–100% |
| 0 / 6 / 0 | 0–0% |
| 2 / 0 / 0 | 100–100% |

Przed zmianą licznik zwracał tylko kilometry i liczbę luk. Dolna granica to 2/10, górna (2+2)/10. Cofnięcie 2 → 0 bez przejechanego odcinka daje null. GapCount nie określa długości luki.

## Pliki i odbiór

W game/Assets/_Project dodano Gameplay/EmptyShareBounds.cs i Tests/EditMode/B1209Tests.cs wraz z plikami .meta. Oba GUID unikalne w Assets. Pozostałe pliki w katalogu raportu to STATUS.md, WYNIKI.md, projekt próby i logi wymienione powyżej. git diff --check bez uwag.

Wynik wspólny dla obu skórek, bez podłączania widoków i zmian profilu lub licznika. Unity UNVERIFIED (D107). Nie uruchamiano visual-qa ani testów GIS. Lider uruchamia B1209Tests w zbiorczym EditMode po zajęciu slotu.
