# Budżet kabiny High · codex-city-b3-s25
Domyślny wariant B spełnił cel zlecenia 6 mln tris / 4000 DC w trzech kadrach. Osobny próg właściciela 2800 DC dla Bojar pozostaje przekroczony o 1026.
Player #11 (11a8220e84) → lokalny Win64 z trzema regionami (ec31fe26d6, content 3ad5349334ef), High 1920×1080, kabina i lusterka, limit 60 FPS, 45 s w tym 5 s rozgrzewki, p95.

| Kadr | Tris #11 → po | DC #11 → po | Klatka po, ms p95 | Edytor, siatki tris / drawsEst przed → po |
|---|---:|---:|---:|---|
| Bojary, 612 m | 6 332 743 → 5 449 275 | 4107 → 3826 | 16,670 | 2 009 627 / 1209 → 1 526 256 / 1139 |
| Mączka, 440 m | 6 133 067 → 5 500 436 | 3558 → 3421 | 16,670 | 1 574 080 / 1062 → 1 500 747 / 1047 |
| Mickiewicza, 2038 m | 6 406 678 → 5 467 965 | 3561 → 3450 | 16,671 | 1 377 284 / 924 → 1 146 711 / 897 |

Edytor dał te same liczniki siatek w clear i overcast. Na Mączce dodatkowo raportował instancje: 550 220 / 357 → 457 651 / 338. Na pozostałych kaflach brak osobnego wiersza instancji. Player mierzy całą klatkę.
W B/ są kadry bazowe (opcję importera odtwarza B11), w B3/ i B31/ próby pośrednie, w final/ wynik. Obejrzano PNG w obu pogodach i wycinek 1:1 (detal.png). Korekta przywróciła okna nad prawym murem na Bojarach. Na dwóch pozostałych kadrach drobne różnice dotyczą m.in. dalekiej roślinności. Znormalizowany RMSE w sześciu parach wyniósł 0,00305–0,00961, szczegóły w kadry.csv.
Kod: WorldSceneBuilder.cs, WorldInstances.cs, scripts/import-region.ps1. Zasięg LOD świata ×0,9 na tych trzech scenach High, wcześniejsze odcięcie detalu ulic i działek, wcześniejsze uproszczenie fasad poza Bojarami. Konfiguracja obejmuje inne kamery korzystające z tych scen. Decyzję i wyjątek opisuje ADR 0282.
Dowody: odbior/<kafel>/pc-report.json, frames.csv, Player.log, screen.png, przed-player.txt, final/<kafel>/<pogoda>/stats.txt. Build Win64 zakończył się z 0 błędów i 7 ostrzeżeniami. Próba z osobnym importem Low po High powodowała reset NoGround i została odrzucona. Odbiór pochodzi ze wspólnego importu Low,High.
Cztery wymagane zestawy GIS: 63 testy zaliczone (testy.txt). Odbiór dotyczy statycznych kadrów. Przejścia LOD podczas jazdy, Ultra i pełny build ze wszystkimi sąsiadami pozostają poza pomiarem. Raporty playera mają charakter informacyjny.
Lider: po integracji zaimportować trzy kafle z -Tiers Low,High -CityBudget B -BuildTarget Win64, powtórzyć cab-*-high60 w pełnym buildzie i osobno rozliczyć 2800 DC dla Bojar. Lokalną pętlę odtwarza pwsh artifacts/codex-city-b3-s25/porownanie.ps1 -Budget B pod slotem heavy.
