# Wyniki · codex-wave24-prep-s25

Pakiet przygotowawczy DW670 jest gotowy do integracji. Gałąź codex-wave24-prep-s25, wersja zweryfikowanego pakietu b5750abf5.
Przed → po: 0 → 4 skrypty wykonawcze z -WhatIf. Plan bez zmian: 21 nowych kafli, 8 istniejących na dojeździe, 31 wizyt i 30 przejść.
Pliki pakietu w artifacts/regen-wave-24-s25: README.md, common.ps1, prepare.ps1, chain.ps1, reimport.ps1, final.ps1, catalog.py, check-corridors.py. Przebieg i komendy zapisano w STATUS.md.
Dowody obok raportu: whatif.log (4 kroki i oczekiwana blokada cache bez SHA), korytarze.log (3 przypadki syntetyczne), budzety.log (4 moduły, 63 testy zaliczone w 90,75 s).
Bramki wykonawcze obejmują indeks offline, SHA i rozmiary, NoData i rejestr IDW, kontrolę trasy po build_region, turn_restrictions, szwy i oba kierunki przejazdu.
Obecny cache.csv wykazuje 40 brakujących z 44 godeł NMT i tyle samo ORTO. Odbiór rzeczywistych danych i sprawdzenie pełnej ścieżki po scaleniu codex-gugik-etap6-s25 pozostają otwarte.
Unity, ingest i build_world nie były uruchamiane. Liczba nowych renderów: 0. Ocena PNG, pomiary przed/po i przejazd HGV: UNVERIFIED.
Lider: po integracji obu gałęzi wykonaj z katalogu repozytorium polecenie poniżej. Warunki uruchomienia produkcyjnego i kolejność prac podaje README pakietu.

```powershell
foreach ($s in 'prepare','chain','reimport','final') { & "./artifacts/regen-wave-24-s25/$s.ps1" -WhatIf }
```
