# bialystok-pieczurki — niedostępny

Stan w 85a82251a — graf, trasa [m] 3271.68, ADR 0367. Odzyskaj manifest i sprawdź SHA produktów. Uzgodnij przekrój z Bojarami po obu stronach pasa dzielącego.

Przeczytaj artifacts/bialystok-pieczurki/WYNIKI.md.

Przeczytaj artifacts/tile-bialystok-pieczurki-s25/WYNIKI.md.

- bialystok-bojary, w175054472 — krawędź asfaltu L [m od osi], pobocze L

- bialystok-bojary, w223704943 — krawędź asfaltu P [m od osi], pobocze P, pobocze L

Do pomiaru po pozyskaniu grafów — bialystok-bagnowka, bialystok-pieczurki-grabowka, bialystok-skorupy

Pracuj we własnym worktree. Uzgodnij poprawki z sąsiadem, zapisz wyjątki jako authored_overrides. Pliki wspólne zostaw integratorowi.

Po uzupełnieniu grafów uruchom pod slotem heavy

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m tools.worldgen.qa.seams --tiles bialystok-pieczurki,bialystok-bagnowka,bialystok-bojary,bialystok-pieczurki-grabowka,bialystok-skorupy --md szwy.md
```

Odbiór wymaga wyjaśnienia każdego FAIL i N/D na trasie, kontroli pasów, zapór i podłoża w obu kierunkach, zielonych budżetów GIS, obu scen, przejazdu Win64 i porównania PNG High clear/overcast przed i po. Zapisz logi, SHA produktów i WYNIKI.md.
