# B-6507 · Dostęp do sprzętu
Gałąź codex-g89-b6507-s25. SHA kodu 046621743c4d486a734ec90ebbbf19bdaf4df0b8.
Przed fc8c2f65468c7e60de0f13327dc1085e49668ffa brak modelu i testów karty (0 przypadków, brak wyniku operacji).
Po zmianie Game.Gameplay.CinemaUnload.Check i Game.Tests.EditMode.B6507Tests (6 przypadków). Dodano CinemaUnload.cs i B6507Tests.cs z dwoma unikalnymi .meta oraz wpisy STATUS.md.

WORKING_VALUE od drzwi [z,T,A,U,behind], [z,a,V], [unused], [] przy zdejmowaniu [V,T,U] daje 4 wystąpienia przeszkód i 3 ID [A,a,z] ordinal. Wspólne z raz. Cel T w [B,T], [A,T] wymaga [A,B]. Dostęp bez przeszkód daje 0 ID. Rzędy są listami odwołań. Duplikat wewnątrz rzędu lub listy celów, brak celu w ładunku i wadliwe ID powodują ArgumentException. Unknown i Incompatible kończą operację przed walidacją z null zamiast listy.

.NET SDK 10.0.404, checked. Kopie trzech źródeł zgodne SHA-256. build.log obejmuje kompilację biblioteki i klasy NUnit przed dodaniem programu. Offline.cs to kopia asercji bez atrybutów Test, wywoływana przez Program.cs. offline.log 6/6 PASS, 24/24 asercje (liczba wywołań Assert i CollectionAssert w źródle). budget.log 77/77 PASS w 109,54 s. Pomiarów przed wdrożeniem dla GIS nie wykonywano.

Powtórzenie z worktree w PowerShell

    $p='C:/Users/matma/Documents/Claude/kamion/artifacts/codex-g89-b6507-s25/proba'
    dotnet build $p
    dotnet run --project $p
    $env:PYTHONDONTWRITEBYTECODE=1
    cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

D107 Unity UNVERIFIED. Lider uruchamia zbiorcze EditMode i potwierdza 6 przypadków w XML. Bez Unity, build_world i visual-qa. BACKLOG-S84.md nieobecny na gałęzi.
