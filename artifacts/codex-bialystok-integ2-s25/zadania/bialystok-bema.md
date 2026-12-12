# bialystok-bema — niedostępny

Stan w 85a82251a — pin, trasa [m] —, ADR 0365 (raport). Dołącz produkty ekipy. Zweryfikuj HGV i wybierz legalny plac. Odrzuć w210298223 (access=no).

Przeczytaj artifacts/bialystok-bema/WYNIKI.md.

Przeczytaj artifacts/tile-bialystok-bema-s25/WYNIKI.md.

Do pomiaru po pozyskaniu grafów — bialystok-antoniuk, bialystok-piaski, dw669-starosielce, dw669-wiadukt

Pracuj we własnym worktree. Uzgodnij poprawki z sąsiadem, zapisz wyjątki jako authored_overrides. Pliki wspólne zostaw integratorowi.

Po uzupełnieniu grafów uruchom pod slotem heavy

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m tools.worldgen.qa.seams --tiles bialystok-bema,bialystok-antoniuk,bialystok-piaski,dw669-starosielce,dw669-wiadukt --md szwy.md
```

Odbiór wymaga wyjaśnienia każdego FAIL i N/D na trasie, kontroli pasów, zapór i podłoża w obu kierunkach, zielonych budżetów GIS, obu scen, przejazdu Win64 i porównania PNG High clear/overcast przed i po. Zapisz logi, SHA produktów i WYNIKI.md.
