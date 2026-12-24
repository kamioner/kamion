# Porządki 24.12.2026

| Dysk | Wolne na początku, GiB |
|---|---:|
| C | 46,62 |
| D | 45,78 |
| E | 73,00 |

## Kontrola przed usuwaniem

Wykryłem niezależne procesy usuwania na E. Procesy Git 27468 i 18160 od 11:33:11 usuwały chroniony codex-oferty-przebudowa-s25. Moje zlecenie ruszyło o 11:38. PID 41256 usuwał codex-podlasie-produkty62-s25. Próba git worktree prune -n -v wskazała także chronioną rejestrację. Nie wykonuję globalnego prune przy takim wyniku.

## Scalone worktree

Sprawdziłem listy z lead-s25, pliki p i p2 w lokalizacjach tymczasowych, dokument przejęcia lidera oraz cli.status. Dla codex-disk-cleanup92-s25 próba rmwt.ps1 -DryRun wskazała katalog na E i alias, właściwe wywołanie odmówiło z powodu braku .git. Następnie rejestracje obu scalonych katalogów zniknęły poza moim procesem. Nie odtwarzałem wpisów. Gałęzie zostawiłem.

## Osierocone katalogi

- Usunąłem E:\kamion-wt\codex-disk-cleanup92-s25 i alias. Rozmiar 1 697 473 573 B. Zweryfikowałem exit=0, merge-base --is-ancestor względem main, brak wpisu Git, pliku .git, aktywnego procesu z nazwą zadania i wewnętrznych linków.
- Usunąłem pozostałość E:\kamion-wt\codex-podlasie-produkty62-s25 i alias po tych samych kontrolach. Zmierzyłem 4 334 357 168 B bezpośrednio przed usunięciem. Niescalony codex-game-triage126-s25 pozostawiłem mimo braku rejestracji.
