# S29 • Powrót do bazy i rozliczenie kursu

Propozycja na bazie 58c28bb1b. Fala 33 obejmuje niezależne obliczenia dla istniejących modeli. Włączenie do widoków wymaga osobnego odbioru D105. D102 obowiązuje w całym rozliczeniu. D103 ogranicza AI do scen próbnych. D104 i D106 pozostawiają dane świata i magazyny bez zmian. Według D107 Unity uruchamia lider przy odbiorze.

## Fala 33

| ID | Cel | Istniejący kontrakt | Próba offline |
|---|---|---|---|
| [B-1001](../../artifacts/codex-game-triage33-s25/zadania/b1001.md) | Zobaczyć, które powroty pojawiły się po rozładunku | `BackhaulIndex.cs → Find` | Odblokuj jeden kurs, wycofaj drugi, przestaw pozostałe i powtórz ID. Każda zmiana występuje raz. Odwrotny kierunek i samo sortowanie dają puste różnice. |
| [B-1002](../../artifacts/codex-game-triage33-s25/zadania/b1002.md) | Wskazać dostawę, która otworzyła oferty klienta | `ClientUnlockEvidence.cs → DeliveryIds` | Przepleć dostawy dwóch klientów, duplikat i wpis bez zapłaty. Przed progiem brak ID, po czwartej zapłacie nadal ID trzeciej. Przy progu zero brak dokumentu. |
| [B-1003](../../artifacts/codex-game-triage33-s25/zadania/b1003.md) | Odnaleźć nierozpoznane kwity według definicji kursu | `PaidClients.cs → Orphans` | Usuń z mapowania dwie definicje, przywróć jedną i zbuduj nowy raport. Zostają wyłącznie kwity drugiej. Poprzedni raport pozostaje bez zmian. |
| [B-1004](../../artifacts/codex-game-triage33-s25/zadania/b1004.md) | Prześledzić narastanie i wyrównanie niedoboru | `CashReconciliation.cs → Audit` | Wprowadź niedobór, dzień bez ruchu i wyrównanie. Suma jest ujemna, pozostaje bez zmian, po czym wraca do zera. Luka w dniach przerywa obliczenie. |
| [B-1005](../../artifacts/codex-game-triage33-s25/zadania/b1005.md) | Rozróżnić korektę godziny od przeniesienia kwitu na inny dzień | `ReceiptConflict.cs → Find` | Porównaj przesunięcie wewnątrz dnia, na północ i wstecz przez północ. Sama zmiana kwoty zachowuje dzień. Identyczna kopia pozostaje poza listą konfliktów. |
| [B-1006](../../artifacts/codex-game-triage33-s25/zadania/b1006.md) | Wyjaśnić zmianę wyceny tankowania przy tej samej wersji cennika | `QuoteArchive.cs → Capture` | Zmieniaj osobno wolne miejsce w baku i cenę w danych testowych. Przy jednakowym koszcie i różnych składnikach obie flagi są aktywne. Brak wyceny daje brak porównania. |
| [B-1007](../../artifacts/codex-game-triage33-s25/zadania/b1007.md) | Sprawdzić, ile brakuje do pokrycia paliwa z zapłaty | `OfferMargin.cs → ResultPln` | Dla straty odwróć znak wyniku, dla zera i zysku zwróć zero. Przy braku szacunku zachowaj brak wartości. Sprawdź granicę jednego grosza. |
| [B-1008](../../artifacts/codex-game-triage33-s25/zadania/b1008.md) | Wyjaśnić, dla którego dojazdu brakuje wyceny | `EmptyLegComparison.cs → Calculate` | Sprawdź brak A, brak B, brak obu i znany zerowy dojazd. Po zamianie stron zamieniają się stany. Dwa znane zera dają remis. |
| [B-1009](../../artifacts/codex-game-triage33-s25/zadania/b1009.md) | Odczytać skumulowany wynik firmy od wybranego poranka | `CompanyDaySeries.cs → Project` | Wybierz środek serii z pustym dniem i zakupem dokładnie o północy następnej doby. Porównaj z ręczną sumą w oknie. Dla brakującego końca zwróć brak wyniku. |
| [B-1010](../../artifacts/codex-game-triage33-s25/zadania/b1010.md) | Poznać czas do pośredniego zjazdu na pętli przez Tykocin | `NavEta.cs → RemainingSeconds` | Na grafie testowym przejedź dwa razy przez ten sam punkt. Druga wizyta ma większe S. Sprawdź sumę czasów części względem całej trasy, zmianę limitu, równe S i brak trasy. |

## Kandydaci do oceny po integracji

To tytuły do sprawdzenia z właścicielami modułów. Nie mają przydzielonych plików.

- B-1011 — Powiązać utracony powrót ze zmianą dostępności rampy
- B-1012 — Odtworzyć listę ofert sprzed wyjazdu z bazy
- B-1013 — Wyodrębnić przejazdy bez przypisanego oddziału
- B-1014 — Porównać koszt planowanego i wykonanego dojazdu do rampy
- B-1015 — Wskazać pierwszą dostawę po przerwie w historii firmy
- B-1016 — Odnaleźć najdłuższy odcinek bez możliwości zawrócenia na makiecie S8
- B-1017 — Odróżnić dwie bramy tego samego zakładu w planie GPS
- B-1018 — Przeliczyć czas do bramy po pominięciu postoju w Knyszynie
- B-1019 — Wskazać ostatni wspólny zjazd dwóch wariantów objazdu
- B-1020 — Zachować wybrany wjazd do bazy po odwróceniu kierunku pętli
- B-1021 — Utrzymać zaznaczenie kwitu po zmianie skórki i sortowania
- B-1022 — Przenieść filtr nierozpoznanych dostaw między skórkami
- B-1023 — Wrócić z podglądu kosztu do właściwego wariantu oferty
- B-1024 — Zachować fokus na zjeździe po odświeżeniu planu trasy
- B-1025 — Wyjaśnić brak porównania dwóch wycen w obu skórkach
- B-1026 — Sprawdzić kolejność AI po wycofaniu pierwszego auta z kolejki testowej
- B-1027 — Wykryć powtórne przydzielenie tej samej zatoki na makiecie
- B-1028 — Odtworzyć rozjazd kolumny AI przy dwóch sąsiednich bramach testowych
- B-1029 — Rozpoznać zamianę dwóch identycznych urządzeń po wznowieniu
- B-1030 — Porównać zakres pedału przed i po przerwaniu kalibracji
