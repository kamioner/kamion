# bialystok-bacieczki-lence — niedostępny

Stan w 85a82251a — graf, trasa [m] 542.89, ADR 0382. Odzyskaj manifest i sprawdź SHA produktów. Porównaj pięć południowych przecięć z Bacieczkami Północ.

Przeczytaj artifacts/bialystok-bacieczki-lence/WYNIKI.md.

Przeczytaj artifacts/tile-bialystok-bacieczki-lence-s25/WYNIKI.md.

Do pomiaru po pozyskaniu grafów — bialystok-bacieczki-polnoc

Pracuj we własnym worktree. Uzgodnij poprawki z sąsiadem, zapisz wyjątki jako authored_overrides. Pliki wspólne zostaw integratorowi.

Po uzupełnieniu grafów uruchom pod slotem heavy

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m tools.worldgen.qa.seams --tiles bialystok-bacieczki-lence,bialystok-bacieczki-polnoc --md szwy.md
```

Odbiór wymaga wyjaśnienia każdego FAIL i N/D na trasie, kontroli pasów, zapór i podłoża w obu kierunkach, zielonych budżetów GIS, obu scen, przejazdu Win64 i porównania PNG High clear/overcast przed i po. Zapisz logi, SHA produktów i WYNIKI.md.
