# Fala 18 gry · codex-game-triage18-s25

Dyspozycja lidera z 14.12.2026, 13:55. Podstawa to docs/owner/BACKLOG-S23.md na c714e757b. Wykorzystano 15 szkiców z codex-game-backlog23-s25, format fali 16 i osobne nazwy testów Wave18*. Commit kart 0ade23cb0.

## Kolejność dla lidera

Wszystkie 15 kart można zlecić równolegle w osobnych worktree. Każda wytwarza własne wejścia testowe. Żadna nie wymaga wcześniejszego scalenia innej karty ani nowej decyzji właściciela. Zalecana kolejność odbioru jest następująca.

1. Porównaj B-401–403 i B-415 na pętli Białystok → S8 → Jeżewo → DW671 → Tykocin → Białystok → S8. Przy indeksach 0 i 5 oczekuj osobnych wizyt w Białymstoku, przy 1 i 6 osobnych wyjazdów. Sprawdź ochronę osi, aktualność odnogi i brak przeniesienia gotowości portalu między wizytami. Po porównaniu zleć B-416 (B-401–403 i D98). B-415 dostarcza diagnostykę.
2. Odbierz B-404 i B-414 na powtórzonym ID. B-437 wymaga B-401 i B-404. B-414 pozwala dodatkowo sprawdzić wznowienie.
3. B-405–409 rozlicz oddzielnie. Historia zasila B-419, oferty B-421, wycena B-424, stanowiska B-422. D102 obowiązuje już teraz. Do B-423 potrzebne będą B-405 i B-325.
4. B-410 i B-411 odbierz na śladach laboratoryjnych D103. B-187 jest wzorcem tylko do pierwszego enter. Integrację ruchu odłóż do scalenia B-334/335.
5. Odbierz detektor B-412 przed B-431 oraz próbki B-413 przed miksem B-440.

| ID | Karta | Zależność S23 |
|---|---|---|
| B-401 | [petla](zadania/petla.md) | ADR 0288 |
| B-402 | [osie](zadania/osie.md) | ślady osi |
| B-403 | [rozjazd](zadania/rozjazd.md) | graf z rozjazdem |
| B-404 | [wsie](zadania/wsie.md) | syntetyczne granice |
| B-405 | [klienci](zadania/klienci.md) | D102 |
| B-406 | [powrot](zadania/powrot.md) | D102, lista dostępnych ofert |
| B-407 | [wycena](zadania/wycena.md) | D102, cena z danych |
| B-408 | [mleczarnia](zadania/mleczarnia.md) | Zambrów A, dane testowe |
| B-409 | [wiata](zadania/wiata.md) | Grajewo, Wiórowa |
| B-410 | [luka](zadania/luka.md) | D103, ślady syntetyczne |
| B-411 | [wylot](zadania/wylot.md) | D103, sygnały testowe |
| B-412 | [biegi](zadania/biegi.md) | ślad AMT |
| B-413 | [rozbryzg](zadania/rozbryzg.md) | dane RoadWetness |
| B-414 | [objazd](zadania/objazd.md) | lokalne ID wizyt |
| B-415 | [zapas](zadania/zapas.md) | ADR 0266, ślad w pamięci |

## Dowody kontroli

W katalogu zadania przed pracą było 0 kart, po pracy jest 15. Zmienione dokumenty obejmują powyższe pliki w zadania/, WYNIKI.md i STATUS.md. Wszystkie 15 opisów odbioru porównano z kolumną odbioru S23. Wszystkie wskazane pliki odniesienia istnieją w bazie.

Z list zapisu usunięto wspólny prefiks game/Assets/_Project/. Dla 25 kart AI dopisano deklarowane pośrednio .meta. Porównanie bez rozróżniania wielkości liter dało 60 różnych ścieżek fali 18 (15 modułów, 15 testów i 30 .meta), 0 powtórzeń, 0 trafień w istniejące pliki, 0 kolizji z 73 wpisami 15 kart fali 16 i 0 ze 100 wpisami AI. STATUS.md jest lokalny dla każdego worktree. Przy scalaniu lider łączy wpisy statusu. Dowody mają oddzielne katalogi g18-*-s25.

Zakres wyłącznie dokumentacyjny. Bez implementacji, importu, Unity, visual-qa, pomiarów playera i testów GIS. Stan budżetów nie był ponownie weryfikowany.

Pierwsza kontrola lidera z katalogu zadania — Get-Content zadania/petla.md,zadania/osie.md,zadania/rozjazd.md,zadania/zapas.md -Encoding utf8
