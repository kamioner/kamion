# bialystok-krywlany-olmonty — brak szwów

Stan w 85a82251a — graf + manifest, trasa [m] 1760.86, ADR 0376. Wyjaśnij kolizję dachu z jezdnią i powtórz obie trasy.

Przeczytaj artifacts/bialystok-krywlany-olmonty/WYNIKI.md.

Przeczytaj artifacts/tile-bialystok-krywlany-olmonty-s25/WYNIKI.md.

Do pomiaru po pozyskaniu grafów — bialystok-dojlidy-izabelin

Pracuj we własnym worktree. Uzgodnij poprawki z sąsiadem, zapisz wyjątki jako authored_overrides. Pliki wspólne zostaw integratorowi.

Po uzupełnieniu grafów uruchom pod slotem heavy

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m tools.worldgen.qa.seams --tiles bialystok-krywlany-olmonty,bialystok-dojlidy-izabelin,bialystok-krywlany,dw678-01 --md szwy.md
```

Odbiór wymaga wyjaśnienia każdego FAIL i N/D na trasie, kontroli pasów, zapór i podłoża w obu kierunkach, zielonych budżetów GIS, obu scen, przejazdu Win64 i porównania PNG High clear/overcast przed i po. Zapisz logi, SHA produktów i WYNIKI.md.
