# Porządki 15.12.2026 • codex-disk-cleanup10-s25
GB dziesiętne, rozmiary logiczne bez punktów ponownej analizy. Aliasy na C pominięte. Pomiary w trakcie pracy innych zleceń.
## Wolne przed
- C 136056868864 B
- D 26126823424 B
- E 101579382784 B
## Osierocone na C przed sprzątaniem
- codex-g19-oferty-s25 1981516675 B
- codex-odbior-g19-g20-s25 1980456404 B
- codex-regen-generatory-s25 18288224439 B
- codex-testy-napraw-s25 3483507 B
- odbior-bialystok-dojlidy-zabludowska-s25 6212451017 B
- odbior-bialystok-pieczurki-s25 3135997193 B
- tile-bialystok-dojlidy-stoczni-s25 6597399724 B
## Kontrola
Na D 28 zarejestrowanych worktree. 25 chronionych kafli, chroniony codex-build12-integ3-s25 i dwa niescalone post12. Brak D:\kamion-archive. Wstępny dry run prep3 potwierdził odłączanie junctionów. Raport prep3 wskazuje na jedyną kopię wejść do stagingu.
## D i przebieg kontroli
Kafle chronione na D zajmują łącznie 172277579659 B. D:\kamion-backup zajmuje 3858118441 B. Wszystkie 28 pomiarów game/Library na D dały 0 B.
- Automatyczna kontrola odrzuciła komendę zabezpieczenia danych i usunięcia siedmiu sierot oraz osobną komendę usunięcia Library codex-swiat-runtime-s25 (3888940049 B). Komunikat „blocked by policy”. Bez zmian.
- Przed usunięciem sierot zabezpieczyć produkty GLB z codex-regen-generatory-s25 oraz prywatny derived/bialystok-dojlidy-stoczni, którego zabrakło w głównym repo podczas kontroli.
- uv cache prune zakończył się po 300 s oczekiwania na blokadę. Bez wymuszania. W pomiarze artifacts brak cli-try*.log powyżej 50 MB.
- Próba git worktree prune -n wskazała w trakcie pracy chroniony tile-podlaskie-100-075-s25. Nie wykonano globalnego prune.
