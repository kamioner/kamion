# G106 · S101 · Zbiórka owoców z podlaskich plantacji

Gałąź codex-game-triage106-s25, baza 620b979942. Backlog 21eb7611b8, karty po korekcie 0c825f299d.
Zarezerwowano B-8201–8215 w lead-s25/backlog-reserved.txt. Liczba kart, zweryfikowanych task.md i wpisów G106 w queue.txt wzrosła z 0 do 15 w każdej kategorii. Potwierdzono ostatnie 15 wierszy bezpośrednio po dopisaniu. Kolejka jest konsumowana na bieżąco.

## Kolejność i zależności

Kolejność zlecenia według zlecenia.txt. B-8201–8206 obejmują dojazd i przygotowanie chłodni, B-8207–8211 przewóz i dostęp do ładunku, B-8212–8215 odbiór i zwroty. Wszystkie mogą ruszyć równolegle. Każda karta w zadania/ jest samodzielna. CargoFit.cs tylko do odczytu, identyczny blob 7892dd9eefaddf16e189a9da1530cc2f47f73114 w bazie i na main.

## Kontrola

sciezki.txt zawiera 60 unikalnych ścieżek. Porównano z worktree, drzewem main i 138 plikami manifestów oraz kart, w tym G16, UI i AI. Kolizje z S87 spadły z dwóch ścieżek do zera po zastąpieniu BerryPickupOrder przez BerryGatePass. Zamiast ponownie wyceniać klasy owoców B-8214 rozlicza kaucje. Osobnych katalogów kart KTL i kierownic nie znaleziono. Zakres ograniczono do nowych modeli Gameplay i Tests/EditMode z metadanymi. Zweryfikowano treść 15 task.md po zapisie z env.md, podstawionym nagłówkiem i kartą.

## Odbiór

Tylko dokumenty i zlecenia. Nie uruchamiano Unity, visual-qa, generatorów ani testów GIS. Implementacja, podłączenie do gry i wyniki testów UNVERIFIED. Bez kolejnego planisty i odbioru w kolejce zgodnie z instrukcją równoległą.
Lider po realizacji sprawdza cli.status, WYNIKI.md, cztery pliki każdej karty na SHA oraz zbiorczy XML D107 według klas B8201Tests–B8215Tests. Zalicza wyłącznie komplety Passed.
