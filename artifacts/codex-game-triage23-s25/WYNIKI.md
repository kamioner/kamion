# Fala 23 · 15.12.2026

Na bazie bf34e0957 wybrano 10 z 30 tematów BACKLOG-S25. Wszystkie można zlecić od razu. Kolejność oznacza priorytet przydziału. Żadna karta nie czeka na wynik innej. Pierwsze cztery pokrywają po jednej decyzji właściciela.

| Kolejność | Karta | Istniejąca zależność do odczytu | Dowód odbioru |
|---|---|---|---|
| 1 | [B-602 · cena](zadania/cena.md) | FuelQuote i QuoteArchive | Macierz cen i objętości |
| 2 | [B-609 · hamowanie](zadania/hamowanie.md) | TrafficColumn i TrafficBody | Zwłoka hamowania według ID |
| 3 | [B-617 · osie](zadania/osie.md) | ContactStrip w TileLab, ADR 0546 | Profil pod kołami w mm |
| 4 | [B-625 · glify](zadania/glify.md) | SkinCatalog i UiFonts | Lista brakujących glifów i zrzuty |
| 5 | [B-601 · saldo](zadania/saldo.md) | CashReconciliation.Audit | Pierwsza różnica w PLN |
| 6 | [B-604 · kwity](zadania/kwity.md) | CashEvent przed Audit | Obie wersje kwitu |
| 7 | [B-605 · klient](zadania/klient.md) | DeliveryLedger, PaidClients i ClientProgress | ID trzech dostaw |
| 8 | [B-606 · dojazd](zadania/dojazd.md) | OfferMargin.Calculate | Różnica kosztów w PLN |
| 9 | [B-610 · szarpanie](zadania/szarpanie.md) | TrafficColumn i stały krok fizyki | Szarpnięcia czoła i końca |
| 10 | [B-615 · ruszanie](zadania/ruszanie.md) | TrafficColumn i stały krok fizyki | Grupy ruszania według ticków |

## Kontrola przed przydziałem

- Przed selekcją 0 kart w katalogu zadania tej fali. Po selekcji 5 kart EditMode i 5 PlayMode. Sprawdzono istnienie plików odniesienia. Z 30 ścieżek zapisu 30 jest unikatowych i żadna nie istniała w bazie. To 5 klas Gameplay, 10 plików testowych oraz ich meta.
- Porównano nazwy plików z kartami w artifacts/{codex-ui-skorki-s25,codex-ruch-ai-plan-s25,codex-swiat-runtime-s25}/zadania (17 + 25 + 20 dokumentów). Zero trafień. Skórki, ruch i kod proceduralny pozostają tylko do odczytu. Każdy wykonawca prowadzi własny STATUS.md w swoim worktree i osobny katalog dowodów. Wpisy statusowe łączy lider.
- B-602 opisuje wynik wyceny. M06 nadal wymaga ceny dodatniej do zakupu. B-617 mierzy kontakt na syntetycznej parze powierzchni przez publiczne API TileLab. B-615 symuluje harmonogram klatek. Nie są to wyniki z playera.
- Pozostałe 20 tematów pozostaje w S25 poza wyborem. Ten commit dokumentacyjny nie zmienia gry. Unity, visual-qa i testów GIS nie uruchamiano.

Lider może rozpocząć od przeglądu pierwszej czwórki przez `Get-Content artifacts/codex-game-triage23-s25/zadania/cena.md,artifacts/codex-game-triage23-s25/zadania/hamowanie.md,artifacts/codex-game-triage23-s25/zadania/osie.md,artifacts/codex-game-triage23-s25/zadania/glify.md` i przydzielić każdą kartę w oddzielnym worktree.
