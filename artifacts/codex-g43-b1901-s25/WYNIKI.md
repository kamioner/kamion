# B-1901 · codex-g43-b1901-s25

Baza e2bbd0c2d4 bez BACKLOG-S38.md. Zakres według karty w zleceniu.
Próba offline PASS na SDK 10.0.404. Z katalogu głównego worktree wykonaj
`dotnet run --project artifacts/codex-g43-b1901-s25/proba`.
Projekt kopiuje rzeczywiste CargoFit.cs i CrateOwnerBalance.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity.

## Porównanie WORKING_VALUE

Dla typu X otwarcie A +4, B +1. Wydanie A 1 w sekundzie 9, zwrot B 3 w sekundzie 10, zwrot A 5 w sekundzie 11. Stan na sekundę 10 obejmuje zwrot B. Ruch A z sekundy 11 pozostaje poza wynikiem.
Model porównawczy utworzony na potrzeby próby sumował wszystkie grupy i pokazywał 3 skrzynki (baza.txt). Nie był częścią gry.
Po zmianie Pallets daje Compatible, A ma 5 długu i 0 nadpłaty, B ma 0 długu i 2 nadpłaty. Null daje Unknown, None daje Incompatible, oba bez wierszy (dotnet.txt).

Jedno podpisane saldo początkowe na parę właściciel–typ, ujemne oznacza nadpłatę. Brak salda oznacza zero. Ruch ma dodatnią liczbę sztuk, IsReturn oznacza zwrot. Walidacja obejmuje także przyszłe wpisy. Wynik zachowuje grupy zerowe i sortuje po obu ID ordinalnie. Błędne dane zgłaszają ArgumentException lub jej podtyp, przekroczenie zakresu long dla końcowej liczby sztuk zgłasza OverflowException. Karta nie podaje stawek ani progów. Wynik w sztukach bez wyceny i księgowania.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/CrateOwnerBalance.cs oraz .meta
- game/Assets/_Project/Tests/EditMode/B1901Tests.cs oraz .meta
- artifacts/codex-g43-b1901-s25/ zawiera STATUS.md, WYNIKI.md, baza.txt, dotnet.txt, gis.txt, proba/Program.cs i proba/proba.csproj.

GIS przez wgpy.cmd, 77 zaliczonych w 83,09 s (gis.txt).
`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B -m pytest -p no:cacheprovider -q -rs --tb=short tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

Unity UNVERIFIED zgodnie z D107. Lider uruchamia pięć testów B1901Tests przy zbiorczym odbiorze EditMode. Bez zmian widoków, profilu i scen, bez visual-qa.
