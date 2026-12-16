# Fala 28 · codex-game-triage28-s25 · 16.12.2026

Dyspozycja 05:20, [BACKLOG-S27](../../docs/owner/BACKLOG-S27.md), baza 388013a18. Z 15 szkiców B-801–815 w codex-game-backlog27-s25 wybrano 10. W zadania/ było 0 kart, jest 10. Commit kart 146330e43. Przydziały zastępują odpowiednie szkice g27, nie uruchamiać obu wersji.

## Kolejność przydziału i zależności

Każdą próbę można rozpocząć niezależnie z bazy w osobnym worktree. P1 oznacza scenariusz odczytu na rozwidleniu Maczki, odtwarzany na makiecie. Kolejność w tabeli służy porównaniu wyników po integracji.

| Karta | Zależność | Cel |
|---|---|---|
| [B-802](zadania/b802.md) | P1 | Powiązać oczekiwanie z konkretnym przejazdem |
| [B-803](zadania/b803.md) | P1 | Nie zgubić budżetu przy zawróceniu |
| [B-815](zadania/b815.md) | P1 | Utrzymać płynność przy kolejce aktywacji |
| [B-801](zadania/b801.md) | P1 | Wczytać właściwy wylot z Maczki |
| [B-804](zadania/b804.md) | graf pętli | Dokończyć okrążenie bez fałszywej mety |
| [B-805](zadania/b805.md) | GPS | Usłyszeć skręt za granicą mapy |
| [B-806](zadania/b806.md) | graf pętli | Wznowić właściwe okrążenie |
| [B-807](zadania/b807.md) | D102 | Zachować cenę przy nalewaniu przez północ |
| [B-808](zadania/b808.md) | D102 | Ochronić firmę przed spóźnionym kwitem |
| [B-813](zadania/b813.md) | tor F | Zachować akustykę kabiny pod wiaduktem |

## Kontrola zakresu

Porównanie list zapisu dało 40/40 unikalnych ścieżek, 20 istniejących plików gry i 10 nowych par test + meta. Dziewięć prób EditMode, jedna PlayMode z referencją Game.Audio. STATUS.md każdego wykonawcy pozostaje lokalny dla jego gałęzi, dowody mają osobne katalogi. Brak wspólnych zapisów z falami 26–27 i codex-ruch-ai-plan-s25. FuelLedger i DeliveryReceipt w fali 26 są tylko do odczytu.

Pominięto B-809 (AI), B-810–811 (kierownica i skrzynia H), B-812 (sterownik AMT), B-814 (skórki). Bez zapisu do UI, Traffic, Input, Vehicle, zasobów KTL i danych świata. W tym worktree nie ma osobnych kompletów kart UI, KTL ani kierownic. Porównanie z ich pełnymi listami pozostaje UNVERIFIED. Lider przed przydziałem powinien sprawdzić ewentualne rezerwacje poza tymi katalogami, szczególnie w Gameplay i World.

## Dowody i dalszy krok

Cztery zestawy GIS przez wgpy.cmd, 77 passed in 105.40s. Komenda w STATUS.md. Zmiany obejmują tylko STATUS.md, ten raport i karty. Bez Unity, visual-qa i PNG, bo nie zmieniono gry ani obrazu. Wyniki scenariuszy i osiągi playera pozostają UNVERIFIED. Bez push i scalania.

Lider zaczyna od Get-Content artifacts/codex-game-triage28-s25/zadania/b802.md. Zachować kontrolny ślad przed integracją B-801. Po integracji porównać pętlę Białystok–Knyszyn–Tykocin–S8–Białystok bez przerwy i po wznowieniu. Zła wizyta, wjazd na niegotową drogę albo druga wypłata blokują odbiór.
