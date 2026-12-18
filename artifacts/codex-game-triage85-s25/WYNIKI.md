# G85 · S80 · Wystawa skamieniałości

Po rezerwacji G84 do B-6015 wybrałem S80 i B-6101–6115. W tej serii przed pracą i po niej liczba rezerwacji, kart, task.md i wpisów kolejki wzrosła w każdej kategorii z 0 do 15. Dopisałem tylko zadania gry, bez planisty i odbioru.

## Kolejność i zależności

Kolejność wpisu rosnąca. B-6101–6105 dotyczą przygotowania, B-6106–6110 obsługi dostawy, B-6111–6115 ekspozycji, przejazdu i zwrotu. Wszystkie można wykonywać równolegle. Każda przyjmuje niezależne dane. Jedyna zależność z gry to istniejące Game.Gameplay.CargoFit.Check z Feature.Pallets na main 64c81ca48d. Scalenie dokumentu S80 nie blokuje wykonania.

## Dowody i ograniczenia

- docs/owner/BACKLOG-S80.md, zadania/*.md oraz sciezki.txt. 15 modeli i 15 klas B6101Tests–B6115Tests wraz z parami .meta dają 60 unikalnych ścieżek. Brak trafień nazw modeli i testów w drzewie game/Assets badanego main oraz w 1392 dostępnych plikach kart i zleceń z kontroli (codex-*/zadania/*.md poza G85 oraz codex-g8[0-4]-*/task.md).
- W głównym katalogu artifacts sprawdzono po jednym wpisie B na planistę w lead-s25/backlog-reserved.txt, zgodność 15 codex-g85-bNNNN-s25/task.md z env.md, podstawionym card-header-game.txt i kartą oraz zgodność listy nazw z lead-s25/queue.txt zaraz po dopisaniu.
- Dokumentacja i zlecenia. Wykonanie kart, integracja z grą, GIS, Unity i visual-qa pozostają UNVERIFIED. Bez zmian gry, świata i ustawień. D107 przewiduje sprawdzenie offline przez wykonawców.
- Lider po scaleniu implementacji sprawdza cztery pliki każdej karty na badanym SHA i porównuje klasy oraz liczby przypadków z raportami i XML zbiorczego EditMode. Braki pozostają UNVERIFIED.
