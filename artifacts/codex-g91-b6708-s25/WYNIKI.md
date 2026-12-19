# B-6708 · codex-g91-b6708-s25
SHA kodu i testów b6140cef82541caf1dc9c76f64b9a115155a94aa. Baza 7145348830650709b6233df50b483018da557807 bez modelu i przypadków B6708, brak pomiaru czasu operacji przed zmianą.
Dodano Gameplay/BowlingLiftTrips.cs, Tests/EditMode/B6708Tests.cs pod game/Assets/_Project i dwa unikalne .meta.
Po zmianie Game.Gameplay.BowlingLiftTrips.Plan grupuje FIFO. Jedna paleta zajmuje jedno miejsce, jazda trwa dodatnią liczbę całkowitych minut, powrót może trwać zero.
WORKING_VALUE z,A,a,b,c o masach 6,5,4,1,9 g przy 10 g i 2 miejscach daje [z],[A,a],[b,c] (6,9,10 g). Trzy jazdy po 5 min i dwa powroty po 3 min dają 21 min w obu próbach.
Pusta kolejka daje 0 kursów i 0 min. 11 g przy 10 g daje Overweight. Błędne dane i przepełnienie czasu dają InvalidData. Unknown i Incompatible blokują plan. Brak częściowych wyników.
.NET SDK 10.0.404 skompilował kopie modelu, CargoFit oraz Game.Tests.EditMode.B6708Tests (9 przypadków, NUnit 3.14.0). Program konsolowy wykonał kopię bez atrybutów NUnit z własnym porównaniem wartości. PASS 9/9, 87 asercji. Log offline.log.
`pwsh -NoProfile -File artifacts/codex-g91-b6708-s25/proba/run.ps1`
`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
Budżety po zmianie PASS 77/77 w 120,82 s (budget.log). Brak pomiaru przed zmianą.
BACKLOG-S86.md nieobecny. Bez build_world i visual-qa. Unity UNVERIFIED zgodnie z D107. Lider sprawdza 9 przypadków w XML zbiorczego EditMode.
