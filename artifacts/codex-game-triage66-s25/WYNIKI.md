# Fala 66 · S61 · Miód z podlaskich pasiek

Zarezerwowano i zlecono B-4201–4215. Wcześniejsze zakresy do B-4115 były zajęte. Temat S61 to propozycja planisty. Liczba kart, plików task.md i wpisów tej serii w kolejce wzrosła z 0 do 15 w każdej kategorii. Po zapisie każda nazwa występowała raz.

## Kolejność i zależności

Wszystkie 15 można uruchomić równolegle. Kolejność fabularna i kolejka obejmują odbiór i załadunek (4201–4204), kontrolę i rozlew (4205–4209), dystrybucję (4210–4213), kaucje i powrót (4214–4215). Każda karta dostaje dane bezpośrednio. Wspólny odczyt Gameplay/CargoFit.cs, zgodny z main d17d11918e. Bez podpinania do scen i zapisu gry.

## Dowody i zakres

- docs/owner/BACKLOG-S61.md, STATUS.md, zadania/b4201.md do b4215.md oraz sciezki.txt. Manifest zawiera 60 różnych ścieżek gry, po dwa pliki C# i dwa .meta na kartę. Brak trafień na main oraz w 135 sprawdzonych dokumentach UI, KTL, ruchu AI, kierownic i triage. STATUS.md pozostaje lokalny dla każdej gałęzi.
- W katalogu wspólnym artifacts zapisano codex-g66-bNNNN-s25/task.md z env.md, nagłówkiem gry i kartą. Sprawdzono odczyt treści, rezerwacje w lead-s25/backlog-reserved.txt i wpisy w lead-s25/queue.txt.
- Tylko dokumenty. Bez uruchamiania Unity, wizualnego QA, testów GIS i kompilacji. Realizacja kart i wyniki testów UNVERIFIED. Bez kolejnego planisty i bez powtórnego zlecenia odbioru.

## Lider

Po integracji sprawdź na wybranym SHA cztery pliki na kartę według sciezki.txt i raporty offline. Do odbioru D107 dołącz tabelę klas, liczby przypadków i XML. Za odebrane uznaj tylko komplet Passed, pozostałe oznacz UNVERIFIED.
