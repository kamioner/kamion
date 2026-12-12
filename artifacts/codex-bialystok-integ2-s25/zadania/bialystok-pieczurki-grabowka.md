# bialystok-pieczurki-grabowka — niedostępny

Stan w 85a82251a — pin, trasa [m] —, ADR 0373 (raport). Dołącz produkty ekipy. Sprawdź zgodność z Pieczurkami po dołączeniu obu grafów.

Przeczytaj artifacts/bialystok-pieczurki-grabowka/WYNIKI.md.

Przeczytaj artifacts/tile-bialystok-pieczurki-grabowka-s25/WYNIKI.md.

Do pomiaru po pozyskaniu grafów — bialystok-bagnowka-sowlany, bialystok-pieczurki

Pracuj we własnym worktree. Uzgodnij poprawki z sąsiadem, zapisz wyjątki jako authored_overrides. Pliki wspólne zostaw integratorowi.

Po uzupełnieniu grafów uruchom pod slotem heavy

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m tools.worldgen.qa.seams --tiles bialystok-pieczurki-grabowka,bialystok-bagnowka-sowlany,bialystok-pieczurki --md szwy.md
```

Odbiór wymaga wyjaśnienia każdego FAIL i N/D na trasie, kontroli pasów, zapór i podłoża w obu kierunkach, zielonych budżetów GIS, obu scen, przejazdu Win64 i porównania PNG High clear/overcast przed i po. Zapisz logi, SHA produktów i WYNIKI.md.
