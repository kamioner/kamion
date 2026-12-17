# B-1703 • codex-g41-b1703-s25

Start 36f0a0379 zawiera bazę 56bd151e3. Dowody lokalne w worktree, w artifacts/codex-g41-b1703-s25/.

## Porównanie

Dane prób WORKING_VALUE. A ma nastawę 20 i limit 5 kg, B ma 60 i 5 kg. Temperatury w dziesiątych °C. Pierwsza partia 5 kg dopuszcza [20,60], druga 5 kg tylko [20,20]. Limit 4.

| Deklaracja | CargoFit przed (przed.log) | Match po (po.log) | Węzły |
|---|---|---|---|
| null | Unknown | Unknown | 0 |
| None | Incompatible | Incompatible | 0 |
| Refrigeration | Compatible | Matched B,A | 4 |

CargoFit bada wyłącznie wyposażenie. DFS odwiedził pusty przydział, A, B i B,A. Pierwszy wybór A blokował drugą partię. Przy limicie 3 wynik to LimitReached bez częściowego planu. Dwie partie wymagające A dały NoSolution po 2 węzłach przy limicie 2.

Przyjęto kolejność manifestu i pierwszeństwo A. Liczymy korzeń i dopuszczalne prefiksy. Zero węzłów oznacza LimitReached, ujemny limit to InvalidInput. Pusta lista mieści się w korzeniu. Zerowa pojemność wyłącza komorę. Odejmowanie z dostępnej pojemności i przywracanie przy wycofaniu chroni przed przepełnieniem sum kg. Licznik jest sprawdzany przed zwiększeniem. Koszt w najgorszym przypadku wykładniczy, pamięć liniowa. Model opisuje pojedynczy załadunek bez osi czasu.

## Odtworzenie

- `dotnet run --project artifacts/codex-g41-b1703-s25/proba` — SDK 10.0.404, C# 9, PASS, 15 sprawdzeń wyniku i kontrola kolejności. proba/proba.csproj kopiuje rzeczywiste CargoFit.cs i ChillCompartmentMatch.cs do obj przed kompilacją. Brak atrap silnika. proba/Program.cs powtarza również bazę.
- `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` — gis.log, 77 passed w 83,44 s.
- Pliki gry pod game/Assets/_Project/ to Gameplay/ChillCompartmentMatch.cs i Tests/EditMode/B1703Tests.cs wraz z dwoma .meta. Poza nimi tylko wymienione pliki próby, logi, STATUS.md i WYNIKI.md.
- Unity UNVERIFIED (D107). Lider uruchamia 5 testów B1703Tests w zbiorczym EditMode. Bez zmian widoków, zapisu, scen i CargoFit. Bez visual-qa i buildów.
