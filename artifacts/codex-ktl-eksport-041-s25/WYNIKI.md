# KTL etap 3, partia 041

Eksport wstrzymany przed kontrolą danych. Wersja wejściowa 8f6f2291e2. Lista tiles.txt zawiera 100 unikalnych ID.

## Kontrola integracji

Historia zawiera scalenie 0a53c81d20, ale polecenie `git log --oneline HEAD..codex-etap3-plan-s25` pokazuje cztery późniejsze commity poza HEAD, w tym 8aa98dc579 i 733f04305c. Istnieją export_batch.py i schema.decode z poprawkami Q4, ale brakuje tools/worldgen/ktl/check_offline.py. Eksporter szuka zależności w katalogu Q4-05.
`git log --oneline HEAD..codex-ktl-q4-08-s25` pokazuje również cztery niescalone commity, od 15ceb47419 do 887849e9c2. Pozostałe karty Q4 01–07 i 09 potwierdzone w historii.

## Pomiary

- Oceniono 0/100. OK i BLOCKED nieustalone. Brak podstaw do oceny NMT i BDOT.
- Nowe pliki KTL w tej próbie 0 → 0. Min/max bajtów, SHA-256 kafli i czas eksportu nie dotyczą tej próby. Bez zmian manifest.json i last-run.json przez to zadanie.
- Bez odczytu offline podlaskie-122-106, podlaskie-123-083 i podlaskie-123-098.
- Cztery zestawy budżetowe pytest przez wgpy.cmd, 77 zaliczonych w 117,11 s (budget.log). Bez Unity, visual-qa i build_world zgodnie z zakresem.

## Następny krok lidera

Zintegrować Q4-08 i brakujące zmiany planu, zachowując obsługę szwu i limity schema.decode z Q4. Udostępnić zaktualizowaną bazę i ponowić partię 041 z tiles.txt oraz kontrolą offline.
