# bialystok-porosly — brak szwów

Stan w 85a82251a — graf + manifest, trasa [m] 1590.68, ADR 0292. Zweryfikuj filtr drogi serwisowej przy Starosielcach Zachód.

- bialystok-starosielce-zachod, w248109972 — droga po drugiej stronie

Pracuj we własnym worktree. Uzgodnij poprawki z sąsiadem, zapisz wyjątki jako authored_overrides. Pliki wspólne zostaw integratorowi.

Po uzupełnieniu grafów uruchom pod slotem heavy

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m tools.worldgen.qa.seams --tiles bialystok-porosly,bialystok-knyszynska,bialystok-starosielce-zachod,dw669-bacieczki --md szwy.md
```

Odbiór wymaga wyjaśnienia każdego FAIL i N/D na trasie, kontroli pasów, zapór i podłoża w obu kierunkach, zielonych budżetów GIS, obu scen, przejazdu Win64 i porównania PNG High clear/overcast przed i po. Zapisz logi, SHA produktów i WYNIKI.md.
