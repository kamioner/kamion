# bialystok-bagnowka — brak Win64

Stan w 9acf8fff9 — graf + manifest, trasa [m] 528.07, ADR 0368. Sprawdź wlot Brzechwy i oba przecięcia ronda na południu.

Przeczytaj artifacts/bialystok-bagnowka/WYNIKI.md.

Przeczytaj artifacts/tile-bialystok-bagnowka-s25/WYNIKI.md.

Pracuj we własnym worktree. Uzgodnij poprawki z sąsiadem, zapisz wyjątki jako authored_overrides. Pliki wspólne zostaw integratorowi.

Po uzupełnieniu grafów uruchom pod slotem heavy

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m tools.worldgen.qa.seams --tiles bialystok-bagnowka,bialystok-bagnowka-sowlany,bialystok-pieczurki,bialystok-wygoda,dw676-suprasl-02 --md szwy.md
```

Odbiór wymaga wyjaśnienia każdego FAIL i N/D na trasie, kontroli pasów, zapór i podłoża w obu kierunkach, zielonych budżetów GIS, obu scen, przejazdu Win64 i porównania PNG High clear/overcast przed i po. Zapisz logi, SHA produktów i WYNIKI.md.
