# Druga fala zleceń gry · s25

Na gałęzi `codex-game-triage2-s25`, baza `6de225885`, przygotowano **15 zleceń** z [BACKLOG-S21](../../docs/owner/BACKLOG-S21.md). Przed pracą w katalogu zadań było 0 kart, po pracy jest 10 S i 5 M (estymaty WORKING_VALUE). Pierwszeństwo mają utrata sterowania lub ustawień i ciągłość przewozu. Dalsze pozycje dotyczą widoku z kabiny, dostępności, dźwięku i światła.

| Lp. | ID | Karta z listą plików i kryterium odbioru | Rozmiar | Próba |
|---:|---|---|:---:|---|
| 1 | B-190 | [Odłączenie kierownicy przy wciśniętym pedale](zadania/powrot-kierownicy.md) | M | EditMode |
| 2 | B-163 | [Odzyskanie ustawień po przerwanym zapisie](zadania/kopia-ustawien.md) | M | EditMode |
| 3 | B-155 | [Aktywny przewóz po odjeździe od załadunku](zadania/aktywny-przewoz.md) | M | PlayMode |
| 4 | B-156 | [Wyszukiwanie przewozów przy drganiach kabiny](zadania/skan-na-postoju.md) | M | PlayMode |
| 5 | B-157 | [Odzyskanie postępu GPS na powtórzonym odcinku](zadania/kolejna-wizyta.md) | S | PlayMode |
| 6 | B-141 | [Lewe pióro i granica wytarcia szyby](zadania/luk-piora.md) | M | EditMode |
| 7 | B-188 | [Dostęp do ustawień padem po zmianie wartości](zadania/fokus-pada.md) | S | PlayMode |
| 8 | B-189 | [Odłączenie pada podczas przypisywania przycisku](zadania/pad-podczas-przypisania.md) | S | PlayMode |
| 9 | B-191 | [Kalibracja skrętu i wspólnej osi pedałów](zadania/kalibracja-osi.md) | S | EditMode |
| 10 | B-146 | [Ochrona przypisań z nowszej wersji gry](zadania/nowsze-przypisania.md) | S | EditMode |
| 11 | B-167 | [Przebieg i czas jazdy przy rzadszym odczycie deski](zadania/licznik-trasy.md) | S | PlayMode |
| 12 | B-168 | [Zegar kabiny i ETA przy drobnej korekcie słońca](zadania/zegar-eta.md) | S | EditMode |
| 13 | B-144 | [Łagodne łączenie dźwięku sprężarki](zadania/petla-sprezarki.md) | S | pytest |
| 14 | B-185 | [Skok światła przy wymianie latarni na Low](zadania/nocna-pula-low.md) | S | PowerShell i Win64 |
| 15 | B-193 | [Polskie nazwy na mapie i wyświetlaczu kabiny](zadania/glify-nawigacji.md) | S | PlayMode |

## Zakres i dowody

- Porównano ID z 15 wierszami [pierwszej fali](../codex-game-triage-s25/WYNIKI.md). Powtórzeń 0. Pominięto decyzje właściciela i prace tile-*. B-221 poczeka na B-155, bo oba zmieniają FullMapView. Rozliczenie B-161 wymaga decyzji właściciela.
- Sprawdzono 29 istniejących ścieżek i 11 planowanych (6 testów oraz 5 plików .meta). W 105 parach kart wykryto 0 wspólnych ścieżek zapisu. Każda karta rezerwuje osobny katalog raportu i STATUS.md. B-155, B-156 i B-157 współdzielą zachowanie GPS. Po integracji sprawdzić skan na postoju, wybór, odjazd, otwarcie mapy i drugi przejazd przez ten sam odcinek.
- [Cztery bramki GIS](budzety-gis.txt) zaliczyły 77 testów w 116,45 s. To jeden pomiar dla niezmienionej bazy gry. Zmienione pliki to STATUS.md, ten raport, log i 15 kart. Kod, dane i ustawienia gry bez zmian.
- Bez implementacji, uruchamiania wykonawców, Unity, importów, buildów i nowych PNG. Brak zmiany obrazu do porównania. Wyniki w playerze i wizualne przed/po są UNVERIFIED. Karty wymagają High clear i overcast, oględzin PNG oraz prób właściwych dla usterki.

## Następny krok lidera

Przypnij aktualny SHA i rozdziel karty na osobne worktree według wolnych miejsc w limicie 15 agentów. Sprawdź najpierw, czy późniejsze scalenia nie zamknęły luki. Unity uruchamiaj zgodnie z kolejką heavy. Lista do przydziału jest dostępna przez `Get-ChildItem C:/Users/matma/Documents/Claude/kamion/artifacts/codex-game-triage2-s25/zadania/*.md`.
