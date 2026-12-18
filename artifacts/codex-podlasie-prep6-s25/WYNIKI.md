# Podlasie prep6 • 18.12.2026

Cache w `F:\kamion-archiwum\cache-prep` odtworzony dla 36/36 kafli. Katalog bazowy powstał od zera. 435 ścieżek, 303 unikalne pliki, 11 224 406 111 B bez powtórzeń. Wspólne pliki są dowiązaniami twardymi NTFS na F. Cache tylko do odczytu przez zadania. Rejestr i indeksy SHA 36/36. Rozmiary i SHA-256 zgodne z manifestami. Pobrania GUGiK po zerwaniach wznowione. XYZ przeliczone na ASC bez interpolacji według prep. OSM Geofabrik © OpenStreetMap contributors, ODbL.

36 nowych task.md w artifacts, stare treści zachowane z sekcją prep6 na końcu. Dopisano 36 pozycji do lead-s25/queue.txt. Sprawdzono poprzednią zawartość i pojedyncze wystąpienie każdej nazwy. Produkty 0 → 0.

**20 kart ma zatwierdzone pokrycie.** Pozostałe 16 jest w Data/Plans/podlasie-s25/blocked*.csv, również z wcześniejszych partii. Pełny cache nie uzupełnia luk danych. Lider powinien rozwiązać blokady przed budową, w tym sprawdzić PRG dla 108-063 oraz PRG/BDOT i granicę dla 120-107. Nie zmieniano manifestów, rejestru ani bramki pokrycia.

Kontrole skryptem prep5 scripts/stage-podlasie.ps1 z -CacheRoot wskazującym katalog kafla. CheckOnly 3/3, kreska oznacza brak uruchomienia. Cztery zestawy budżetowe 77/77. Bez stagingu do Data/raw, build_world, Unity, visual-qa i PNG. Brak zmian wizualnych.

Dowody w tym katalogu obejmują sha.csv, audit.log, cache-path.txt, check.log, tests.log i queue-added.txt. W gałęzi zmieniono STATUS.md oraz pliki prep6 w artifacts (ids.txt, cache.py, cache-path.txt, dispatch.py, WYNIKI.md).

| Kafel | Pliki | SHA | Pokrycie | Brak NMT (węzły) | Brak orto (px) | CheckOnly exit | Zadanie |
|---|---:|---|---|---:|---:|---:|---|
| podlaskie-057-111 | 12 | OK | w coverage.csv | 0 | 0 | 0 | tile-podlaskie-057-111-r2-s25 |
| podlaskie-059-113 | 14 | OK | w coverage.csv | 0 | 0 | — | tile-podlaskie-059-113-r2-s25 |
| podlaskie-061-108 | 12 | OK | w coverage.csv | 0 | 0 | — | tile-podlaskie-061-108-r2-s25 |
| podlaskie-062-099 | 12 | OK | w coverage.csv | 0 | 0 | — | tile-podlaskie-062-099-r2-s25 |
| podlaskie-063-107 | 12 | OK | w coverage.csv | 0 | 0 | — | tile-podlaskie-063-107-r2-s25 |
| podlaskie-067-106 | 15 | OK | w coverage.csv | 0 | 0 | — | tile-podlaskie-067-106-r2-s25 |
| podlaskie-069-118 | 15 | OK | w coverage.csv | 0 | 0 | — | tile-podlaskie-069-118-r2-s25 |
| podlaskie-071-083 | 15 | OK | w coverage.csv | 0 | 0 | 0 | tile-podlaskie-071-083-r2-s25 |
| podlaskie-072-100 | 12 | OK | w coverage.csv | 0 | 0 | — | tile-podlaskie-072-100-r2-s25 |
| podlaskie-079-085 | 12 | OK | w coverage.csv | 0 | 0 | — | tile-podlaskie-079-085-r2-s25 |
| podlaskie-082-058 | 17 | OK | BLOKADA | 3484 | 0 | — | tile-podlaskie-082-058-r2-s25 |
| podlaskie-088-136 | 12 | OK | w coverage.csv | 0 | 0 | — | tile-podlaskie-088-136-r2-s25 |
| podlaskie-088-151 | 15 | OK | w coverage.csv | 0 | 0 | — | tile-podlaskie-088-151-r2-s25 |
| podlaskie-089-153 | 15 | OK | w coverage.csv | 0 | 0 | — | tile-podlaskie-089-153-r2-s25 |
| podlaskie-090-138 | 12 | OK | w coverage.csv | 0 | 0 | — | tile-podlaskie-090-138-r2-s25 |
| podlaskie-090-149 | 13 | OK | BLOKADA | 44 | 0 | — | tile-podlaskie-090-149-r2-s25 |
| podlaskie-090-150 | 12 | OK | BLOKADA | 19 | 0 | — | tile-podlaskie-090-150-r2-s25 |
| podlaskie-090-151 | 12 | OK | BLOKADA | 1 | 0 | — | tile-podlaskie-090-151-r2-s25 |
| podlaskie-091-136 | 12 | OK | w coverage.csv | 0 | 0 | — | tile-podlaskie-091-136-r2-s25 |
| podlaskie-092-155 | 8 | OK | BLOKADA | 9 | 0 | — | tile-podlaskie-092-155-r2-s25 |
| podlaskie-092-156 | 13 | OK | BLOKADA | 1 | 0 | — | tile-podlaskie-092-156-r2-s25 |
| podlaskie-094-159 | 12 | OK | BLOKADA | 66938 | 0 | — | tile-podlaskie-094-159-r2-s25 |
| podlaskie-095-162 | 8 | OK | BLOKADA | 1031 | 0 | — | tile-podlaskie-095-162-r2-s25 |
| podlaskie-097-072 | 12 | OK | w coverage.csv | 0 | 0 | — | tile-podlaskie-097-072-r2-s25 |
| podlaskie-097-122 | 12 | OK | w coverage.csv | 0 | 0 | — | tile-podlaskie-097-122-r2-s25 |
| podlaskie-103-147 | 12 | OK | w coverage.csv | 0 | 0 | — | tile-podlaskie-103-147-r2-s25 |
| podlaskie-104-074 | 9 | OK | w coverage.csv | 0 | 0 | — | tile-podlaskie-104-074-r2-s25 |
| podlaskie-104-151 | 12 | OK | w coverage.csv | 0 | 0 | 0 | tile-podlaskie-104-151-r2-s25 |
| podlaskie-107-154 | 12 | OK | BLOKADA | 88035 | 0 | — | tile-podlaskie-107-154-r2-s25 |
| podlaskie-107-155 | 10 | OK | BLOKADA | 2209001 | 7620901 | — | tile-podlaskie-107-155-r2-s25 |
| podlaskie-108-063 | 12 | OK | BLOKADA | 0 | 0 | — | tile-podlaskie-108-063-r2-s25 |
| podlaskie-109-063 | 7 | OK | BLOKADA | 2925103 | 11313152 | — | tile-podlaskie-109-063-r2-s25 |
| podlaskie-115-121 | 12 | OK | BLOKADA | 1852655 | 0 | — | tile-podlaskie-115-121-r2-s25 |
| podlaskie-117-079 | 12 | OK | BLOKADA | 1 | 0 | — | tile-podlaskie-117-079-r2-s25 |
| podlaskie-120-107 | 12 | OK | BLOKADA | 0 | 0 | — | tile-podlaskie-120-107-r2-s25 |
| podlaskie-124-100 | 9 | OK | BLOKADA | 3730035 | 0 | — | tile-podlaskie-124-100-r2-s25 |
