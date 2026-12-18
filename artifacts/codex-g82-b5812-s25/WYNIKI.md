# B-5812 · Odbiór częściowy
Gałąź codex-g82-b5812-s25. SHA kodu 602e89abcd12f89518e4fce37812d99c540b96d4.
Przed b595fb6821 brak modelu i klasy testowej, 0 przypadków B5812. Po zmianie dodano
game/Assets/_Project/Gameplay/SeedlingHandover.cs i game/Assets/_Project/Tests/EditMode/B5812Tests.cs wraz z .meta.
git grep potwierdził po jednym wystąpieniu obu GUID w metadanych game/Assets.

## Dane i wyniki WORKING_VALUE
Przed kursem A=10, a=5. W kolejności z,a,b,c wpisano A(2+1 dry), a(1+2 dry), A(0+2 broken), A(3+2 dry).
Po dwóch niezależnych przebiegach ten sam wynik. A przyjęto 5, zwrot 3 dry i 2 broken, pozostało 0. Na a przyjęto 1, zwrot 2 dry, pozostały 2.
Próba przekroczenia na a po przyjęciu 1 i zwrocie 1 z 5. Wpis y o indeksie 1 wymaga 4 przy dostępnych 3. Po odmowie nadal 1/1/3, A=10. Późniejsze wpisy pominięte.
Suma dwóch int.MaxValue daje brak stanu bez przepełnienia. Unknown i Incompatible bez operacji.
Założenia modelu: najpierw walidacja całego dziennika po CargoFit. Pusta taca i pusty dziennik dozwolone. Wpis musi rozliczać co najmniej jedną sztukę. Jedna przyczyna na wpis ze zwrotem, kolejne przyczyny w kolejnych wpisach.

## Odtworzenie w worktree, PowerShell
.NET SDK 10.0.404, C# 9, lokalne NUnit 3.14.0. Kopie modelu, CargoFit i klasy NUnit w proba. Offline.cs to kopia klasy bez atrybutów Test, w przestrzeni Offline z własnym licznikiem AreEqual. Uruchomiono tylko próbę konsolową.
~~~powershell
$p='artifacts/codex-g82-b5812-s25/proba'
dotnet build $p --disable-build-servers
dotnet run --no-build --project $p
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~
build.log — 0 ostrzeżeń i błędów. probe.log — 7/7, 85/85 asercji. gis.log — 77/77 w 317,33 s.
Unity UNVERIFIED. Bez build_world, zmian wizualnych i visual-qa. D102 bez zmian.
Lider po integracji fali uruchamia pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 i sprawdza w XML 7 przypadków Game.Tests.EditMode.B5812Tests.
