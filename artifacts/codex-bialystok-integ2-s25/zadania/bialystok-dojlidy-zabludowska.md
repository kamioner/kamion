# bialystok-dojlidy-zabludowska — brak szwów

Stan w 85a82251a — graf + manifest, trasa [m] 1634.03, ADR 0372. Sprawdź dwa zachodnie wyjścia oddalone o 0,453 m.

Przeczytaj artifacts/bialystok-dojlidy-zabludowska/WYNIKI.md.

Przeczytaj artifacts/tile-bialystok-dojlidy-zabludowska-s25/WYNIKI.md.

Do pomiaru po pozyskaniu grafów — bialystok-dojlidy-gorne, bialystok-dojlidy-stoczni

Pracuj we własnym worktree. Uzgodnij poprawki z sąsiadem, zapisz wyjątki jako authored_overrides. Pliki wspólne zostaw integratorowi.

Po uzupełnieniu grafów uruchom pod slotem heavy

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m tools.worldgen.qa.seams --tiles bialystok-dojlidy-zabludowska,bialystok-dojlidy-gorne,bialystok-dojlidy-stoczni --md szwy.md
```

Odbiór wymaga wyjaśnienia każdego FAIL i N/D na trasie, kontroli pasów, zapór i podłoża w obu kierunkach, zielonych budżetów GIS, obu scen, przejazdu Win64 i porównania PNG High clear/overcast przed i po. Zapisz logi, SHA produktów i WYNIKI.md.
