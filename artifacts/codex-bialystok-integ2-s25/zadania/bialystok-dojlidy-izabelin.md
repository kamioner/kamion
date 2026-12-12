# bialystok-dojlidy-izabelin — niedostępny

Stan w 85a82251a — pin, trasa [m] —, ADR 0377 (raport). Dołącz produkty ekipy. Sprawdź wysokość i pobocze w977514050 od strony Dojlid.

Przeczytaj artifacts/bialystok-dojlidy-izabelin/WYNIKI.md.

Do pomiaru po pozyskaniu grafów — bialystok-dojlidy, bialystok-dojlidy-gorne, bialystok-krywlany-olmonty

Pracuj we własnym worktree. Uzgodnij poprawki z sąsiadem, zapisz wyjątki jako authored_overrides. Pliki wspólne zostaw integratorowi.

Po uzupełnieniu grafów uruchom pod slotem heavy

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m tools.worldgen.qa.seams --tiles bialystok-dojlidy-izabelin,bialystok-dojlidy,bialystok-dojlidy-gorne,bialystok-krywlany-olmonty --md szwy.md
```

Odbiór wymaga wyjaśnienia każdego FAIL i N/D na trasie, kontroli pasów, zapór i podłoża w obu kierunkach, zielonych budżetów GIS, obu scen, przejazdu Win64 i porównania PNG High clear/overcast przed i po. Zapisz logi, SHA produktów i WYNIKI.md.
