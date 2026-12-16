# Fala 33 • codex-game-triage33-s25

Baza 58c28bb1b. Z 42 pozycji S28 odjęto 11 kart fali 31 i 10 przydziałów fali 32. Rezerwacja nie potwierdza scalenia. Z pozostałych 21 nie powstaje niezależna dziesiątka.

- B-901 dotyka WorldStreamer w KTL. B-909–910, 926–929 i 942 należą do AI.
- B-915 i 925 zależą od B-906. B-916 czeka też na B-901 i 915. B-936 współdzieli kontroler z B-913.
- B-917–920, 924 i 935 wymagają decyzji. B-930–932 zostawiono do koordynacji sterowników.

## Przydział

Nowy docs/owner/BACKLOG-S29.md zawiera 30 propozycji, w tym 10 kart i 20 dalszych tytułów. Zakres fali obejmuje obliczenia modeli. Integracja z ekranami pozostaje osobnym zadaniem D105. Wszystkie karty można rozpocząć równolegle na bazie wskazanej wyżej. Tabela podaje kolejność przeglądu i wymagane istniejące API.

| Karta | Cel | Zależność |
|---|---|---|
| [B-1001](zadania/b1001.md) | Zobaczyć, które powroty pojawiły się po rozładunku | BackhaulIndex.Find |
| [B-1002](zadania/b1002.md) | Wskazać dostawę, która otworzyła oferty klienta | ClientUnlockEvidence.DeliveryIds |
| [B-1003](zadania/b1003.md) | Odnaleźć nierozpoznane kwity według definicji kursu | PaidClients.Orphans |
| [B-1004](zadania/b1004.md) | Prześledzić narastanie i wyrównanie niedoboru | CashReconciliation.Audit |
| [B-1005](zadania/b1005.md) | Rozróżnić korektę godziny od przeniesienia kwitu na inny dzień | ReceiptConflict.Find |
| [B-1006](zadania/b1006.md) | Wyjaśnić zmianę wyceny tankowania przy tej samej wersji cennika | QuoteArchive.Capture |
| [B-1007](zadania/b1007.md) | Sprawdzić, ile brakuje do pokrycia paliwa z zapłaty | OfferMargin.ResultPln |
| [B-1008](zadania/b1008.md) | Wyjaśnić, dla którego dojazdu brakuje wyceny | EmptyLegComparison.Calculate |
| [B-1009](zadania/b1009.md) | Odczytać skumulowany wynik firmy od wybranego poranka | CompanyDaySeries.Project |
| [B-1010](zadania/b1010.md) | Poznać czas do pośredniego zjazdu na pętli przez Tykocin | NavEta.RemainingSeconds |

B-1008 używa istniejącego OfferMargin.Calculate, B-1009 korzysta z istniejących danych dni. Po scaleniu powtórzyć testy tych par z B-1007 i B-1004. B-1009 pozostawia plik B-921 bez zmian.

## Kontrola i dowody

Od 0 do 10 kart w zadania/*.md. Z list zapisu wyodrębniono 31 unikalnych ścieżek, w tym 9 istniejących, nowy model z .meta i 10 testów z .meta. Wyszukanie nazw plików w 151 dokumentach zadania/*.md i task.md dla UI, AI, KTL, świata runtime, kierownic i fal 16, 31, 32 dało 0 trafień. Wspólny STATUS.md wymaga zachowania wpisów przy integracji.

Cztery zestawy GIS przez wgpy.cmd, test_budget_0221, test_typology_0238, test_world_v31 i test_hero_bridge — 77/77 w 137,33 s. Log gis.log w katalogu dowodów. Zmiany w repo obejmują S29, STATUS.md, karty i ten raport. Bez implementacji, importu, Unity i visual-qa. Wynik działania przyszłych funkcji w grze pozostaje UNVERIFIED.

Lider sprawdza `git diff --stat 58c28bb1b codex-game-triage33-s25`, przekazuje karty jako task.md do g33-b1001-s25 … g33-b1010-s25 i po integracji wykonuje wspólny odbiór EditMode/PlayMode według D107.
