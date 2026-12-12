# bialystok-wygoda — brak szwów

Stan w 85a82251a — graf + manifest, trasa [m] 91.10, ADR 0290. Uzgodnij prawą krawędź asfaltu i pobocze z DW676-01.

- dw676-suprasl-01, w264218019 — krawędź asfaltu P [m od osi], pobocze P

Do pomiaru po pozyskaniu grafów — bialystok-bagnowka

Pracuj we własnym worktree. Uzgodnij poprawki z sąsiadem, zapisz wyjątki jako authored_overrides. Pliki wspólne zostaw integratorowi.

Po uzupełnieniu grafów uruchom pod slotem heavy

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m tools.worldgen.qa.seams --tiles bialystok-wygoda,bialystok-bagnowka,bialystok-bojary,bialystok-industrial-c,dw676-suprasl-01 --md szwy.md
```

Odbiór wymaga wyjaśnienia każdego FAIL i N/D na trasie, kontroli pasów, zapór i podłoża w obu kierunkach, zielonych budżetów GIS, obu scen, przejazdu Win64 i porównania PNG High clear/overcast przed i po. Zapisz logi, SHA produktów i WYNIKI.md.
