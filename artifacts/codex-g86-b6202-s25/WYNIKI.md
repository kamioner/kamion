# B-6202 · Dobór partii

SHA kodu z testami 07a36e647172e246b66a59a358e9ef5835f251d4. Model w 9d3003ee4a.
Przed zmianą (e578c46ac8799e7242e428e2ec0acaf1656a4dfd) brak GelatoLots i B6202Tests, 0 przypadków tej karty. Brak bazowego pomiaru GIS.
Po zmianie dodano Gameplay/GelatoLots.cs i Tests/EditMode/B6202Tests.cs pod game/Assets/_Project oraz oba .meta. Każdy nowy GUID występuje raz w game/Assets.

## Próba offline

.NET SDK 10.0.404, Release, C# 9, 0 błędów i 0 ostrzeżeń. Kopie GelatoLots i CargoFit zgodne z oryginałami według SHA-256.
Game.Tests.EditMode.B6202Tests ma 6 przypadków NUnit. Skrypt tworzy z nich kopię konsolową bez atrybutów NUnit i zastępuje Assert.AreEqual porównaniem object.Equals.
Wynik 6/6, 95/95 asercji. Log [offline.log](offline.log). Budżety GIS 77/77 w 159,59 s, [gis.log](gis.log).

Polecenia z katalogu worktree

```powershell
pwsh -File artifacts/codex-g86-b6202-s25/proba/run.ps1
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

Skrypt wykonuje dotnet build w Release i dotnet run --no-build. Dane WORKING_VALUE i wyniki

- 4 kartony x, dostawa 1439, zapas 11. Wejście later 10, a 5, Z 2, first 1, other 10 innego smaku i short 10 z terminem 1449. Dwa wywołania dały first 1 (1450), Z 2 i a 1 (1451). Stan i kolejność wejścia bez zmian.
- 5 kartonów x, dostawa 10, zapas 2. Kwalifikują się 2 kartony, brak 3, 0 rezerwacji. Pusty magazyn daje brak 5.
- Przy zerowym zapasie termin 10 wykluczony w minucie 10, termin 11 przyjęty zgodnie z [od, do). Zerowy stan partii jest dozwolony. ID partii unikalne w całym wejściu.
- Próg long.MaxValue dopuszczony, przekroczenie odrzucone. Dwie partie po int.MaxValue obsłużone bez sumowania. 11 wariantów błędnych danych. Null i nieznana flaga dały Unknown, pojedyncze cechy i None dały Incompatible, obie wymagane cechy dały Compatible.

Unity UNVERIFIED. Bez build_world, zmian wizualnych i integracji. Lider po zajęciu slotu uruchamia zbiorczy EditMode i potwierdza 6 przypadków w XML.
