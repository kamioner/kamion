# bialystok-zawady-zachod — brak Win64

Stan w 9acf8fff9 — graf + manifest, trasa [m] 2145.76, ADR 0375. Wyjaśnij próbkę trasy bez podłoża po korekcie zapór.

Przeczytaj artifacts/bialystok-zawady-zachod/WYNIKI.md.

Pracuj we własnym worktree. Uzgodnij poprawki z sąsiadem, zapisz wyjątki jako authored_overrides. Pliki wspólne zostaw integratorowi.

Po uzupełnieniu grafów uruchom pod slotem heavy

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m tools.worldgen.qa.seams --tiles bialystok-zawady-zachod,bialystok-bacieczki-polnoc,bialystok-maczka,dk8-wasilkow-01 --md szwy.md
```

Odbiór wymaga wyjaśnienia każdego FAIL i N/D na trasie, kontroli pasów, zapór i podłoża w obu kierunkach, zielonych budżetów GIS, obu scen, przejazdu Win64 i porównania PNG High clear/overcast przed i po. Zapisz logi, SHA produktów i WYNIKI.md.
