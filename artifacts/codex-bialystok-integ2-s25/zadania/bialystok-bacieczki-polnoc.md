# bialystok-bacieczki-polnoc — brak Win64

Stan w 9acf8fff9 — graf + manifest, trasa [m] 1034.06, ADR 0374. Sprawdź zapory i brak trafienia GLB dla w707108023 przy Kleeberga.

Przeczytaj artifacts/bialystok-bacieczki-polnoc/WYNIKI.md.

Pracuj we własnym worktree. Uzgodnij poprawki z sąsiadem, zapisz wyjątki jako authored_overrides. Pliki wspólne zostaw integratorowi.

Po uzupełnieniu grafów uruchom pod slotem heavy

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m tools.worldgen.qa.seams --tiles bialystok-bacieczki-polnoc,bialystok-bacieczki-dobrzyniewo,bialystok-bacieczki-lence,bialystok-kleeberga,bialystok-zawady-zachod --md szwy.md
```

Odbiór wymaga wyjaśnienia każdego FAIL i N/D na trasie, kontroli pasów, zapór i podłoża w obu kierunkach, zielonych budżetów GIS, obu scen, przejazdu Win64 i porównania PNG High clear/overcast przed i po. Zapisz logi, SHA produktów i WYNIKI.md.
