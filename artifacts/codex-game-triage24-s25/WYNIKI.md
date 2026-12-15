# Fala 24 · 15.12.2026

Na bazie ca6bca8dd po odjęciu 10 kart fali 23 z 30 tematów BACKLOG-S25 zostało 20. Do fali 24 wybrano 10. Wszystkie można uruchomić równolegle w osobnych worktree. Numer oznacza priorytet przydziału przy ograniczonej liczbie slotów. Pierwsze cztery pokrywają D102–D105.

| Priorytet | Karta | Test | Zależności tylko do odczytu | Cel |
|---|---|---|---|---|
| 1 | [B-603 · polnoc](zadania/polnoc.md) | EditMode | CashReconciliation | Rozliczyć także dni bez kursów |
| 2 | [B-611 · przesuniecie](zadania/przesuniecie.md) | PlayMode | TrafficColumn, TrafficBody | Ruszyć bez nagłej zmiany odstępu |
| 3 | [B-618 · normalne](zadania/normalne.md) | PlayMode | ContactStrip, RoadJobs | Wykryć fragment łuku z odwróconą nawierzchnią |
| 4 | [B-629 · akcja](zadania/akcja.md) | PlayMode | SkinCatalog, TruckPanel, TruckModel | Zapłacić za paliwo tylko raz |
| 5 | [B-607 · tankowanie](zadania/tankowanie.md) | EditMode | FuelLedger, DeliveryReceipt | Rozliczyć jeden zakup między kursami |
| 6 | [B-612 · bariera](zadania/bariera.md) | PlayMode | TrafficBody, TrafficColumn | Nie hamować za autem zza bariery |
| 7 | [B-613 · wiadukt](zadania/wiadukt.md) | PlayMode | TrafficBody, TrafficColumn | Przejechać pod stojącą kolejką |
| 8 | [B-614 · zatoka](zadania/zatoka.md) | PlayMode | BayQueue, FollowingController | Zwolnić zatokę po rezygnacji |
| 9 | [B-619 · przeswit](zadania/przeswit.md) | PlayMode | ContactStrip | Sprawdzić zapas wysokości pod wiaduktem |
| 10 | [B-623 · kolejnosc](zadania/kolejnosc.md) | PlayMode | ContactStrip | Zlokalizować zmianę drogi przy innej kolejności ukończenia prac |

## Kontrola przydziału

- Przed pracą 0 kart fali 24, po pracy 10. Sprawdzono istnienie źródeł wskazanych w kartach. Żadna nie wymaga wyniku fali 23 ani innej karty fali 24.
- 2 klasy Gameplay z testami EditMode i 8 samodzielnych testów PlayMode. Razem z meta 24 ścieżki zapisu, 24 unikatowe, 0 istniejących w bazie. Porównanie nazw plików z kartami w artifacts/{codex-ui-skorki-s25,codex-ruch-ai-plan-s25,codex-swiat-runtime-s25,codex-game-triage23-s25}/zadania dało 0 trafień w 17 + 25 + 20 + 10 dokumentach. Każdy wykonawca ma własny katalog dowodów. Wpisy STATUS.md z osobnych worktree łączy lider.
- B-603 odtwarza historię z pełnego dziennika. B-607 analizuje istniejące przypisania, bez zmiany formatu kwitu. B-612 i B-613 badają dobór kolumn na makiecie, bo TrafficBody.IAxis działa w XZ. B-614 odtwarza oczekujących poza BayQueue. Próby KTL dotyczą syntetycznej geometrii pasa kontaktu. B-629 sprawdza istniejący panel M06.
- Poza falą pozostają B-608, B-616, B-620–622, B-624, B-626–628 i B-630. Przy kolejnym przydziale sprawdzić dostępność historycznych nazw, danych porównawczych KTL i stan ekranów UI.
- Zmiany tylko w STATUS.md, tym raporcie i dziesięciu dokumentach podlinkowanych w tabeli. Bez zmian gry, uruchamiania Unity, visual-qa, testów GIS i pomiarów playera. Kryteria w kartach dotyczą przyszłego wykonania.

Lider może rozpocząć od przydzielenia g24-polnoc-s25, g24-przesuniecie-s25, g24-normalne-s25 i g24-akcja-s25. Podgląd kart przez `Get-Content artifacts/codex-game-triage24-s25/zadania/*.md -Encoding utf8`.
