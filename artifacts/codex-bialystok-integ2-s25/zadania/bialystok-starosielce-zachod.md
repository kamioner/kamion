# bialystok-starosielce-zachod — brak szwów

Stan w 85a82251a — graf + manifest, trasa [m] 804.98, ADR 0369. Uzgodnij filtr Porosłów i różnicę NMT z DW669 zgodnie z ADR 0369.

Przeczytaj artifacts/bialystok-starosielce-zachod/WYNIKI.md.

- bialystok-porosly, w248109972 — droga po drugiej stronie

- dw669-starosielce, w37732639 — wys. terenu w osi Z [m]

Do pomiaru po pozyskaniu grafów — bialystok-starosielce-klepacze

Pracuj we własnym worktree. Uzgodnij poprawki z sąsiadem, zapisz wyjątki jako authored_overrides. Pliki wspólne zostaw integratorowi.

Po uzupełnieniu grafów uruchom pod slotem heavy

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m tools.worldgen.qa.seams --tiles bialystok-starosielce-zachod,bialystok-porosly,bialystok-starosielce-klepacze,dw669-starosielce --md szwy.md
```

Odbiór wymaga wyjaśnienia każdego FAIL i N/D na trasie, kontroli pasów, zapór i podłoża w obu kierunkach, zielonych budżetów GIS, obu scen, przejazdu Win64 i porównania PNG High clear/overcast przed i po. Zapisz logi, SHA produktów i WYNIKI.md.
