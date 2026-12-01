# Przegląd scaleń od 30.11.2026, 21:00

Punkt odniesienia: `d0a635753`. Przegląd obejmuje obie zmiany IDW, dane Grajewa, route-conn, turnrestr-new, przygotowanie fal 21/22, trzy przebudowy fali 19 i zmianę pakowania `6244a4c6c` (zwykły commit poza listą merge).

## P1 · Publiczna paczka przechodzi z ofertą ukrytą w komentarzu

`scripts/package-windows.py:446` szuka nazwy archiwum w surowej sekcji OpenStreetMap. Renderer w linii 399 pomija wiersze zaczynające się od `#`. W syntetycznej migawce jedyna wzmianka to `# kamion-nav-odbl.zip`. Przy poprawnych hashach i potwierdzonym odbiorze wywołanie `--release` zwróciło 0 i zapisało ZIP. Archiwum pochodne znajduje się w paczce, ale wygenerowany THIRD_PARTY_NOTICES.txt nie podaje jego nazwy. Narusza to projektowy warunek wariantu B z §5 dokumentu dystrybucji. Reprodukcja: `test_hidden_offer`. Sprawdzać widoczną treść sekcji OSM po przetworzeniu znaczników.

## P2 · Bramka dwujezdniówki przypisuje via do przeciwnej jezdni

`tools/worldgen/roads/build_world.py:518` wybiera najbliższy węzeł niezależnie dla każdego punktu. W `test_parallel` prawidłowy kierunek ma krawędź od (0,0) do (100,0). Punkt via (50,0) leży dokładnie na niej, lecz węzeł drugiej jezdni (50,6) jest bliższy niż oba końce. Wynik to „brak ścieżki” na istniejącym przejeździe. Problem przypisania istniał przed scaleniem, a nowa bramka zatrzymuje na nim kolejki 19–22. Reprodukcja jest syntetyczna; raport route-conn podaje 14/14 poprawnych tras fali 19 po korekcie. Przy przypisywaniu punktów uwzględnić odległość od geometrii krawędzi i osiągalność kolejnych przystanków.

## P2 · Obcy PBF zastępuje zakazy wszystkich etapów

`tools/worldgen/navgraph/build_stage_restrictions.py:35` liczy SHA wejścia, ale przed zapisem nie porównuje go z przypiętym manifestem Podlaskiego. W `test_wrong_extract` poprawny pusty PBF zastępuje sześć wcześniejszych plików pustymi tablicami, a pole source podaje obcy plik. W rzeczywistej kolejce pętla obejmuje 96 kafli. `artifacts/regen-wave-19-s25/common.ps1:64` sprawdza tylko schemat i typ tablicy. Testy pochodzenia wykrywają podmianę po zapisie. Weryfikować skrót przed pierwszą zmianą pliku. Aktualnie śledzone pliki przeszły testy pochodzenia.

## IDW, Grajewo i częściowa fala 19

- `terrain.py:151` ogranicza spójną ośmiosąsiednią lukę do 16 próbek i odrzuca kontakt z brzegiem. Testy odrzuciły spójną lukę 20 próbek, brak arkusza oraz parę próbek na jezdni. Na jezdni przechodzi pojedyncza próbka. Limit dotyczy składowej. W `test_fragmented_nmt` raster 33 × 33 zawierał 256 rozłącznych braków i wszystkie zostały uzupełnione oraz zaraportowane. Bramka nie ogranicza łącznej powierzchni napraw. Brak uzgodnionego progu zbiorczego, więc nie przypisano temu obserwowanemu zachowaniu priorytetu błędu.
- Raport źródłowy Grajewa podaje zmianę 368 → 0 braków w Grajewo-01 i wynik etapu 22/23 → 23/23 po wymianie arkuszy. Te pomiary pochodzą ze scalenia d05f00987. W tym przeglądzie sprawdzono testy planu i wejść offline.
- Dla Porosłów, Knyszyńskiej i Industrial-C porównano SHA-256 pięciu plików śledzonych na region z build_manifest.json. Wynik 15/15 zgodnych. Kontrola obejmuje treść blobów Git, bez zależności od konwersji LF w checkout. Nie obejmuje nieśledzonych heightmap ani GLB.
- Przygotowanie, łańcuch i finał fal 21 i 22 wykonano z -WhatIf. Odczyt konfiguracji przeszedł dla 23 i 8 nowych kafli. Ten tryb kończy skrypty przed importem i bramkami wykonawczymi.

## Powtórzenie czterech prób

Z katalogu worktree, z nowym krótkim katalogiem tymczasowym:

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q --basetemp=.tmp-review-proof artifacts/codex-review-dawn-s25/test_review.py
```

Asercje w trzech pierwszych próbach dokumentują zachowanie wadliwe w badanej rewizji. Po poprawce należy odwrócić oczekiwania. Czwarta próba dokumentuje zakres limitu IDW.
