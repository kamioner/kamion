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
## Największe katalogi przed usuwaniem
### C • .claude/worktrees
- C win-build 146236750754 B
- C codex-podlasie-prep3-s25 24802939745 B
- C codex-regen-generatory-s25 18288224439 B
- C codex-podlasie-popraw1-s25 13194413501 B
- C tile-bialystok-dojlidy-gorne-s25 12987399139 B
- C agent-a492e5af856a32ed3 11823892192 B
- C codex-swiat-runtime-s25 11420490821 B
- C agent-a1e9a7a0a869fb425 8484099738 B
- C codex-kierownica-g29-s25 7650919517 B
- C tile-bialystok-dojlidy-stoczni-s25 6597399724 B
- C tile-podlaskie-076-124-s25 6523441224 B
- C tile-podlaskie-071-088-s25 6459062964 B
- C tile-podlaskie-076-126-s25 6317565731 B
- C tile-podlaskie-093-060-s25 6311260939 B
- C odbior-bialystok-dojlidy-zabludowska-s25 6212451017 B
- C tile-podlaskie-093-059-s25 6126436305 B
- C tile-podlaskie-093-058-s25 6122236102 B
- C tile-podlaskie-092-060-s25 6114870711 B
- C tile-podlaskie-070-088-s25 6065861595 B
- C tile-podlaskie-075-125-s25 6065328264 B
- C codex-g21-przewod-s25 5568092146 B
- C codex-g21-podpory-s25 5565875849 B
- C codex-nav-industrialc-s25 5565634563 B
- C codex-g21-katalog-s25 5563605380 B
- C codex-g21-brama-s25 5563598911 B
- C codex-g21-maczka-s25 5559258362 B
- C codex-g21-wiadukt-s25 5559257515 B
- C codex-g21-zjazd-s25 5559254406 B
- C codex-disk-cleanup10-s25 5559248276 B
- C codex-build12-petla2-s25 5523809480 B
### D • kamion-wt
- D tile-podlaskie-100-076-s25 8390700014 B
- D tile-podlaskie-069-087-s25 8387507544 B
- D tile-podlaskie-092-062-s25 7609269494 B
- D tile-podlaskie-102-080-s25 7101813287 B
- D tile-podlaskie-098-072-s25 7023944746 B
- D tile-podlaskie-097-069-s25 6929651833 B
- D tile-podlaskie-101-079-s25 6913404622 B
- D tile-podlaskie-101-077-s25 6839370786 B
- D tile-podlaskie-093-063-s25 6822810772 B
- D tile-podlaskie-099-073-s25 6810025214 B
- D tile-podlaskie-070-090-s25 6774569246 B
- D tile-podlaskie-068-086-s25 6772940718 B
- D tile-podlaskie-098-070-s25 6766410671 B
- D tile-podlaskie-101-083-s25 6763479878 B
- D tile-podlaskie-064-082-s25 6756252158 B
- D tile-podlaskie-094-066-s25 6740049596 B
- D tile-podlaskie-093-065-s25 6727236057 B
- D tile-podlaskie-099-075-s25 6697240799 B
- D tile-podlaskie-102-082-s25 6684754323 B
- D tile-podlaskie-067-085-s25 6669464911 B
- D tile-podlaskie-064-084-s25 6606492280 B
- D tile-podlaskie-069-089-s25 6603440455 B
- D tile-podlaskie-066-084-s25 6553066029 B
- D tile-podlaskie-096-068-s25 6281986918 B
- D tile-podlaskie-095-067-s25 6051697308 B
- D codex-build12-integ3-s25 5351529866 B
- D codex-post12-integ4-s25 4759104328 B
- D codex-post12-integ3-s25 4751441118 B
### C • artifacts
- C produkty-podlasie 31924162964 B
- C regen-wave-20-s25 14523318211 B
- C regen-wave-19-s25 13879171996 B
- C codex-podlasie-odbior1-s25 12168335316 B
- C codex-podlasie-prep2-s25 10039926117 B
- C codex-bialystok-produkty2-s25 9985794102 B
- C odbior-bialystok-dojlidy-kolonia-s25 9102770981 B
- C codex-slope2-w669-s25 5830495486 B
- C regen-wave-14-s24 4201925233 B
- C drive-feel-s24 3486543423 B
- C codex-podlasie-popraw1-s25 3468439256 B
- C codex-podlasie-prep-s25 3269479129 B
- C codex-w19-seams-s25 2798496305 B
- C codex-gis-fix-s24 2461195814 B
- C patches2-s24 2090744830 B
- C vqa-wave5 1903314021 B
- C fields4-s24 1687873739 B
- C build12-s25 1643733354 B
- C budget-w7-s24 1638993631 B
- C fields-s24 1483576783 B
- C s8-north-s24 1393570120 B
- C banks-verges-s24 1248827546 B
- C tile-bialystok-pieczurki-s25 1196130782 B
- C plaza-barn-fix-s24 1136364102 B
- C regen-wave-15-s25 1005138678 B
- C vegetation-r3 970987956 B
- C odbior-bialystok-bagnowka-s25 921073736 B
- C impostor-rebake-s24 919332808 B
- C klattow-s24 904681767 B
- C odbior-bialystok-zawady-zachod-s25 891055711 B
### game/Library • dodatnie pomiary C i D
- C win-build 18830890837 B
- C codex-swiat-runtime-s25 3888940049 B
- C codex-podlasie-popraw1-s25 2904220352 B
- C agent-a492e5af856a32ed3 2878327423 B
- C codex-kierownica-g29-s25 2087866321 B
- C codex-g19-oferty-s25 1494599724 B
- C codex-odbior-g19-g20-s25 1493055087 B
- C agent-a1e9a7a0a869fb425 580964730 B
## Usunięte przez rmwt.ps1 na C
Po exit, kontroli kolejek, czystego Git, is-ancestor main i DryRun. Razem 22262745686 B logicznie. Gałęzie pozostawione w chwili usunięcia.
- codex-ktl-19-tilesavemap-s25 5563675179 B
- codex-ktl-16-ktlprovider-s25 5564952701 B
- codex-ktl-14-contactstrip-s25 5570450982 B
- codex-ktl-13-pointrenderer-s25 5563666824 B
