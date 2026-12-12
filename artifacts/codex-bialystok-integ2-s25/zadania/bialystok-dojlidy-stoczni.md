# bialystok-dojlidy-stoczni — niedostępny

Stan w 85a82251a — pin, trasa [m] —, ADR 0371 (raport). Dołącz produkty ekipy. Porównaj GLB obu stron południowego szwu z Zabłudowską.

Przeczytaj artifacts/bialystok-dojlidy-stoczni/WYNIKI.md.

Do pomiaru po pozyskaniu grafów — bialystok-dojlidy-kolonia, bialystok-dojlidy-zabludowska

Pracuj we własnym worktree. Uzgodnij poprawki z sąsiadem, zapisz wyjątki jako authored_overrides. Pliki wspólne zostaw integratorowi.

Po uzupełnieniu grafów uruchom pod slotem heavy

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m tools.worldgen.qa.seams --tiles bialystok-dojlidy-stoczni,bialystok-dojlidy-kolonia,bialystok-dojlidy-zabludowska --md szwy.md
```

Odbiór wymaga wyjaśnienia każdego FAIL i N/D na trasie, kontroli pasów, zapór i podłoża w obu kierunkach, zielonych budżetów GIS, obu scen, przejazdu Win64 i porównania PNG High clear/overcast przed i po. Zapisz logi, SHA produktów i WYNIKI.md.
