# bialystok-bagnowka-sowlany — niedostępny

Stan w 85a82251a — graf, trasa [m] 2353.39, ADR 0378. Odzyskaj manifest i sprawdź SHA produktów. Sprawdź oba kierunki na osiach 81710303 i 305071598.

Przeczytaj artifacts/bialystok-bagnowka-sowlany/WYNIKI.md.

Do pomiaru po pozyskaniu grafów — bialystok-bagnowka, bialystok-pieczurki-grabowka, dw676-suprasl-03

Pracuj we własnym worktree. Uzgodnij poprawki z sąsiadem, zapisz wyjątki jako authored_overrides. Pliki wspólne zostaw integratorowi.

Po uzupełnieniu grafów uruchom pod slotem heavy

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m tools.worldgen.qa.seams --tiles bialystok-bagnowka-sowlany,bialystok-bagnowka,bialystok-pieczurki-grabowka,dw676-suprasl-03 --md szwy.md
```

Odbiór wymaga wyjaśnienia każdego FAIL i N/D na trasie, kontroli pasów, zapór i podłoża w obu kierunkach, zielonych budżetów GIS, obu scen, przejazdu Win64 i porównania PNG High clear/overcast przed i po. Zapisz logi, SHA produktów i WYNIKI.md.
