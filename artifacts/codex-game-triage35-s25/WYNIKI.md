# Fala 35 · wynik triage na c250c424d

Proponuję [S30](../../docs/owner/BACKLOG-S30.md) i [16 kart B-1101–1116](zadania/). W S29 fala 33 zajęła 10 pozycji, a fala 34 kolejne 18. Zgodnie z [raportem 34](../codex-game-triage34-s25/WYNIKI.md) B-1028 czeka na kontrakt przejścia między osiami TrafficColumn, B-1029 na stabilny identyfikator fizycznego urządzenia. Nie zastępujemy go RuntimeId.

## Kolejność dla lidera

Wszystkie źródła z tabeli S30 są już w bazie. Każda karta czyta istniejący model, żadna nie wymaga wyniku innej karty. Poniższa kolejność wynika z priorytetu pętli gry. Można uruchamiać równolegle.

1. B-1101–1106 oraz B-1116 obejmują powrót, rampy, oddziały, dojazdy, przerwy i przebieg trasy.
2. B-1107–1110 przygotowują dane dla obu skórek D105 bez zmian widoków.
3. B-1111–1115 dotyczą klientów, salda, wyniku i pokrycia paliwa w PLN według D102.
4. Po zebraniu logów .NET i scaleniu przez lidera przeprowadzić wspólny odbiór D107 w Unity po zajęciu slotu heavy. Integrację z ekranami zaplanować osobno.

## Dowody i ograniczenia

Zmiany dokumentacyjne obejmują STATUS.md, docs/owner/BACKLOG-S30.md, zadania/b1101.md do b1116.md oraz ten raport. Commit f760235bd zawiera karty i indeks. Przed zmianą w fali było 0 kart, po zmianie 16. Kontrola PowerShell odczytała w każdej karcie ID, D107, dotnet run, NUnit, STATUS.md i UNVERIFIED. Wyrażenie game/Assets/[\w./]+\.cs(?:\.meta)? dało 64 ścieżki, 64 unikalne, 0 istniejących (Test-Path). Select-String -SimpleMatch dla nazw plików w 856 pozostałych śledzonych dokumentach artifacts/*/zadania/*.md dał 0 trafień. Każde zadanie ma własny katalog raportu i dziennika. Sprawdzenie dotyczy tej gałęzi i nie obejmuje nieśledzonych kart spoza worktree.

Bez zmian gry, uruchamiania Unity, budowania świata, visual-qa i testów GIS. Scenariusze w kartach to kryteria przyszłego odbioru, wyniki działania gry pozostają UNVERIFIED. Bez push i scalania.
