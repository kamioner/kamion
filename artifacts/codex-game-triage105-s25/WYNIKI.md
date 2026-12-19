# G105 · Dostawy drzewek owocowych na Podlasiu

Gałąź codex-game-triage105-s25. S50 zajęty, po S99 i rezerwacjach G104 do B-8015 zaproponowałem docs/owner/BACKLOG-S100.md. Rezerwacja 29e035d2b2, backlog f2c5e36d07, karty d495978f1f.

Przed publikacją 0 zleceń G105 w kolejce, tuż po dopisaniu potwierdzono 15 różnych nazw z zlecenia.txt. Każdy task.md odczytano i porównano z env.md, nagłówkiem po podstawieniu nazwy i kartą z zadania/. Rezerwacje w lead-s25/backlog-reserved.txt. Zmiany repo obejmują też STATUS.md i dokumenty w artifacts/codex-game-triage105-s25.

## Kolejność i zależności

Kolejka rosnąco B-8101–8115. Plan nasadzeń 8101–8103, przewóz 8104–8109, dojazd i odbiór 8110–8113, rozliczenie 8114–8115. Wszystkie mogą ruszyć równolegle. Każda dostaje własne dane, czyta CargoFit.cs i używa biblioteki standardowej. Po cztery pliki na kartę w sciezki.txt, kolejno model, meta, test i meta. STATUS.md i dowody osobno w każdym worktree.

Kontrola check.txt podaje SHA main, liczbę sprawdzonych dokumentów, trafienia nazw, kolizje ścieżek w main i liczbę unikalnych ścieżek. Na b2f5cd9cbf83a267419526041824fd4746c7774c było 0 kolizji dla 60 ścieżek. W 1730 dostępnych plikach kart, zleceń i wykazów planistów, UI, ruchu AI, KTL i kierownic znaleziono 0 trafień nazw modeli lub klas testowych.

## Dalszy odbiór

Tylko dokumenty. Implementacja, podłączenie do gry i wyniki testów UNVERIFIED. Bez Unity, visual-qa, build_world i testów GIS. Zgodnie z ostatnią instrukcją bez nowego planisty i zlecenia odbioru. Lider powinien włączyć sciezki.txt do zbiorczego odbioru D107 po scaleniu implementacji. Na badanym SHA sprawdzić cztery pliki każdej karty, cli.status i WYNIKI.md wykonawców. Rozliczać tylko pełne klasy z kompletem przypadków Passed w XML zgodnym z tabelą liczności. Braki pozostają UNVERIFIED.
