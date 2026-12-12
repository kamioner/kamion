# bialystok-bojary — brak szwów

Stan w 85a82251a — graf + manifest, trasa [m] 3266.63, ADR 0290. Uzgodnij krawężniki i szerokość asfaltu z Pieczurkami.

- bialystok-pieczurki, w175054472 — krawędź asfaltu L [m od osi], pobocze L

- bialystok-pieczurki, w223704943 — krawędź asfaltu P [m od osi], pobocze P, pobocze L

Do pomiaru po pozyskaniu grafów — bialystok-sienkiewicza

Pracuj we własnym worktree. Uzgodnij poprawki z sąsiadem, zapisz wyjątki jako authored_overrides. Pliki wspólne zostaw integratorowi.

Po uzupełnieniu grafów uruchom pod slotem heavy

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m tools.worldgen.qa.seams --tiles bialystok-bojary,bialystok-mickiewicza,bialystok-pieczurki,bialystok-sienkiewicza,bialystok-wygoda --md szwy.md
```

Odbiór wymaga wyjaśnienia każdego FAIL i N/D na trasie, kontroli pasów, zapór i podłoża w obu kierunkach, zielonych budżetów GIS, obu scen, przejazdu Win64 i porównania PNG High clear/overcast przed i po. Zapisz logi, SHA produktów i WYNIKI.md.
