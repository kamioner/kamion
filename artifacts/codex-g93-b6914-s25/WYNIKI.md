# B-6914 · Rozliczenie tłoczenia

Gałąź codex-g93-b6914-s25. SHA kodu z testami 4259ab5a1e3b78072679540bb1062bac6eb9de1a, model 8f96a328a2.
SHA-256 modelu i kopii B6C383122D9D2BB8D448D3F3F0B629B80355858B9ACAC881D2B31CE637D8517B.
Dodano Gameplay/FlaxOilInvoice.cs i Tests/EditMode/B6914Tests.cs pod game/Assets/_Project oraz oba .meta. Wcześniej brak modelu i testów tej karty.

## Dane przed i po (WORKING_VALUE)
Stawki 100 gr/kg i 5 gr/butelkę. Z otrzymuje partie 250 i 350 g, łącznie 3 butelki, zaliczka 200 gr. Po agregacji 600 g daje 1 kg rozliczeniowy, 115 gr opłaty, 0 gr dopłaty i 85 gr zwrotu. Gospodarstwo a przy 1001 g, 2 butelkach i zaliczce 100 gr ma 210 gr opłaty, 110 gr dopłaty i 0 gr zwrotu.
Przyjęto wspólne stawki, globalnie unikalne ID partii i pełny zwrot zaliczki przy braku partii. CargoFit ma pierwszeństwo przed walidacją. Unknown i Incompatible dają null. Błędy wejścia i przepełnienia zgłaszane wyjątkami.

## Weryfikacja z katalogu worktree
.NET SDK 10.0.404, NUnit 3.14.0 z lokalnego cache. Game.Tests.EditMode.B6914Tests obejmuje 6 przypadków. Kompilacja 0 błędów i ostrzeżeń (build.log). Osobna konsola Checks.cs z tymi samymi ciałami metod bez atrybutów NUnit i własnymi asercjami wykonała 45/45 (offline.log). GIS 77/77 w 131,52 s (gis.log).

~~~powershell
$p='artifacts/codex-g93-b6914-s25/proba'
Copy-Item game/Assets/_Project/Gameplay/CargoFit.cs,game/Assets/_Project/Gameplay/FlaxOilInvoice.cs $p
dotnet build $p -p:CompileNUnit=true -p:OutputType=Library
dotnet run --project $p
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

Unity UNVERIFIED zgodnie z D107. Lider sprawdza 6 przypadków w XML zbiorczego EditMode. Bez build_world, renderów i integracji z grą.
