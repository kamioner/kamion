# B-1907 · codex-g43-b1907-s25
Baza e2bbd0c2d4. Dane WORKING_VALUE i model przed zmianą zapisano w STATUS.md. CargoFit.Check oceniał wyłącznie deklarację, bez wskazania punktu.
Po zmianie w 9 kombinacjach zachowano wszystkie werdykty. null → Unknown, None → Incompatible, w obu przypadkach 0 ocen.
Pallets → Compatible. Spośród 5 punktów 3 przyjmują komplet 5 sztuk. Z wygrywa z a przy 20 m według Ordinal, A ma 21 m.
C ma limit 4 i brakuje 1 miejsca. D ma limit 3 i brakuje 2 miejsc, a ponadto nie przyjmuje A/X × 2 ani B/Y × 3.
Sam C i pusta lista dają BestId = null. Braki po parach oraz przekroczenie limitu całego zestawu są niezależne.
Przyjęto dodatnie liczby sztuk, niepusty zestaw, unikalne ID punktów, nieujemne metry i limity. Błędne dane zgłaszają wyjątek, suma jest checked.
Pliki gry to Gameplay/CrateHubMatch.cs i Tests/EditMode/B1907Tests.cs pod game/Assets/_Project wraz z .meta.
Dowody obok raportu obejmują STATUS.md, dotnet.log, gis.log i proba/ (proba.csproj, Program.cs oraz kopie CargoFit.cs i CrateHubMatch.cs).
SDK 10.0.404, C# 9, bez atrap silnika. Projekt odświeża kopie z Assets przed kompilacją.
`dotnet run --project artifacts/codex-g43-b1907-s25/proba` — PASS, także agregacja, kolejność, walidacja i przepełnienie.
`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` — 77 passed w 104,71 s.
Bez UI, integracji profilu, księgowania i zmian scen. Dopasowanie nie korzysta z czasu ani kwot.
Unity i visual-qa UNVERIFIED zgodnie z D107. Lider uruchamia 5 testów B1907Tests przy zbiorczym odbiorze EditMode.
