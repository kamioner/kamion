# Porządki 24.12.2026

| Dysk | Wolne na początku, GiB |
|---|---:|
| C | 46,62 |
| D | 45,78 |
| E | 73,00 |

## Kontrola przed usuwaniem

Wykryłem niezależne procesy usuwania na E. Procesy Git 27468 i 18160 od 11:33:11 usuwały chroniony codex-oferty-przebudowa-s25. Moje zlecenie ruszyło o 11:38. PID 41256 usuwał codex-podlasie-produkty62-s25. Próba git worktree prune -n -v wskazała także chronioną rejestrację. Nie wykonuję globalnego prune przy takim wyniku.
