# Porządki na dyskach • 19.12.2026

Usunięto 19 scalonych worktree po exit=0. Zachowano wszystkie gałęzie. Wykonano git worktree prune.

| Dysk | Przed GB | Po GB | Zmiana wolnego GB | Usunięte worktree | Rozmiar logiczny GB |
|---|---:|---:|---:|---:|---:|
| C | 83.8119 | 221.3878 | +137.5758 | 12 | 72.9562 |
| D | 40.8858 | 71.7176 | +30.8317 | 7 | 42.5608 |
| E | 233.8543 | 233.8543 | +0.0000 | 0 | 0.0000 |

Zmiana netto obejmuje równoległe tworzenie i usuwanie worktree przez inne procesy. Rozmiar logiczny może obejmować pliki współdzielone przez twarde dowiązania.

## Dalsze decyzje

Lider może odebrać wyniki i scalić zatwierdzone gałęzie przed kolejnym sprzątaniem. Dla E największy potencjał ma zakończenie retencji build12-s25 po odrębnej decyzji właściciela. Chronione produkty, buildy i aktywne zlecenia pozostawiono. Brak zmian gry, bez Unity, visual-qa i testów GIS.


GB dziesiętne. Rozmiary logiczne bez dowiązań. Pomiary sekwencyjne przy równoległych operacjach lidera i agentów. C obejmuje fizyczne katalogi aliasów w C:/kamion-wt.

Wolne przed pomiarem C 83.812 GB, D 40.886 GB, E 233.854 GB.

## Worktree D

| Katalog | GB |
|---|---:|
| D:\kamion-wt\tile-podlaskie-067-106-r2-s25 | 7.3731 |
| D:\kamion-wt\tile-podlaskie-079-085-r2-s25 | 7.3320 |
| D:\kamion-wt\tile-podlaskie-063-107-r2-s25 | 7.1762 |
| D:\kamion-wt\codex-g100-b7612-s25 | 6.0836 |
| D:\kamion-wt\codex-g101-b7710-s25 | 6.0836 |
| D:\kamion-wt\codex-g97-b7305-s25 | 6.0810 |
| D:\kamion-wt\codex-g100-b7609-s25 | 6.0810 |
| D:\kamion-wt\codex-g100-b7611-s25 | 6.0810 |
| D:\kamion-wt\codex-g100-b7601-s25 | 6.0810 |
| D:\kamion-wt\codex-g100-b7615-s25 | 6.0810 |
| D:\kamion-wt\codex-g101-b7711-s25 | 6.0807 |
| D:\kamion-wt\codex-g100-b7610-s25 | 6.0799 |
| D:\kamion-wt\codex-g100-b7607-s25 | 6.0794 |
| D:\kamion-wt\codex-g97-b7309-s25 | 6.0793 |
| D:\kamion-wt\codex-g101-b7705-s25 | 6.0793 |
| D:\kamion-wt\codex-g100-b7608-s25 | 6.0793 |
| D:\kamion-wt\codex-g101-b7703-s25 | 6.0793 |
| D:\kamion-wt\codex-g97-b7313-s25 | 6.0790 |
| D:\kamion-wt\codex-g97-b7301-s25 | 6.0789 |
| D:\kamion-wt\codex-g96-b7213-s25 | 6.0789 |
| D:\kamion-wt\codex-g101-b7701-s25 | 6.0789 |
| D:\kamion-wt\codex-g101-b7713-s25 | 6.0789 |
| D:\kamion-wt\codex-g101-b7702-s25 | 6.0789 |
| D:\kamion-wt\codex-g101-b7707-s25 | 6.0789 |
| D:\kamion-wt\codex-g91-b6703-s25 | 6.0781 |
| D:\kamion-wt\codex-podlasie-produkty31-s25 | 6.0776 |
| D:\kamion-wt\codex-podlasie-produkty20-s25 | 5.9160 |
| D:\kamion-wt\codex-podlasie-produkty18-s25 | 5.9050 |
| D:\kamion-wt\codex-podlasie-produkty16-s25 | 5.8640 |
| D:\kamion-wt\codex-g56-b3201-s25 | 5.8152 |

## Worktree C

| Katalog | GB |
|---|---:|
| C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build | 67.4166 |
| C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a492e5af856a32ed3 | 11.8239 |
| C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a1e9a7a0a869fb425 | 8.4841 |
| C:\kamion-wt\tile-podlaskie-062-099-s25 | 8.0255 |
| C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-090-138-s25 | 7.9653 |
| C:\kamion-wt\tile-podlaskie-088-151-s25 | 7.7534 |
| C:\kamion-wt\tile-podlaskie-062-099-r2-s25 | 7.6332 |
| C:\kamion-wt\tile-podlaskie-068-116-s25 | 7.5382 |
| C:\kamion-wt\codex-podlasie-luki-s25 | 6.2304 |
| C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-bialystok-dojlidy-gorne-s25 | 6.2265 |
| C:\kamion-wt\codex-g97-b7314-s25 | 6.0836 |
| C:\kamion-wt\codex-g99-b7514-s25 | 6.0829 |
| C:\kamion-wt\codex-g102-b7807-s25 | 6.0813 |
| C:\kamion-wt\codex-g96-b7214-s25 | 6.0811 |
| C:\kamion-wt\codex-g101-b7715-s25 | 6.0811 |
| C:\kamion-wt\codex-g102-b7803-s25 | 6.0810 |
| C:\kamion-wt\codex-g97-b7307-s25 | 6.0810 |
| C:\kamion-wt\codex-g100-b7606-s25 | 6.0810 |
| C:\kamion-wt\codex-g97-b7304-s25 | 6.0810 |
| C:\kamion-wt\codex-g97-b7315-s25 | 6.0810 |
| C:\kamion-wt\codex-g100-b7604-s25 | 6.0810 |
| C:\kamion-wt\codex-g96-b7208-s25 | 6.0808 |
| C:\kamion-wt\codex-g96-b7207-s25 | 6.0807 |
| C:\kamion-wt\codex-g100-b7613-s25 | 6.0807 |
| C:\kamion-wt\codex-g96-b7212-s25 | 6.0806 |
| C:\kamion-wt\codex-g101-b7712-s25 | 6.0806 |
| C:\kamion-wt\codex-g96-b7206-s25 | 6.0806 |
| C:\kamion-wt\codex-g96-b7205-s25 | 6.0805 |
| C:\kamion-wt\codex-g100-b7603-s25 | 6.0803 |
| C:\kamion-wt\codex-g102-b7812-s25 | 6.0799 |

## Worktree E

| Katalog | GB |
|---|---:|
| E:\kamion-wt\build12-s25 | 203.8359 |
| E:\kamion-wt\codex-podlasie-produkty27-s25 | 8.5184 |
| E:\kamion-wt\tile-podlaskie-089-153-s25 | 7.8965 |
| E:\kamion-wt\tile-podlaskie-091-136-s25 | 7.7449 |
| E:\kamion-wt\codex-podlasie-produkty29-s25 | 6.0694 |
| E:\kamion-wt\codex-g71-b4703-s25 | 5.9920 |
| E:\kamion-wt\codex-podlasie-produkty17-s25 | 5.8784 |
| E:\kamion-wt\codex-podlasie-produkty15-s25 | 5.8708 |
| E:\kamion-wt\codex-podlasie-produkty13-s25 | 5.8158 |
| E:\kamion-wt\codex-g11-polskie-nazwy-s25 | 4.9493 |

## artifacts

| Katalog | GB |
|---|---:|
| tile-podlaskie-115-077-s25 | 0.9790 |
| tile-podlaskie-097-122-r2-s25 | 0.6467 |
| tile-podlaskie-072-101-s25 | 0.4950 |
| tile-podlaskie-086-136-s25 | 0.4788 |
| lead-s25 | 0.3480 |
| codex-truck-merge-s25 | 0.2087 |
| neon-paving-s24-out | 0.2064 |
| fields2-s24 | 0.2063 |
| codex-odbior-g39-g41-s25 | 0.2030 |
| neon-farfield-s24 | 0.1985 |
| codex-b268-s25 | 0.1978 |
| codex-odbior-g45-g47-s25 | 0.1957 |
| codex-b975-s25 | 0.1925 |
| codex-odbior-g42-g44-s25 | 0.1888 |
| codex-odbior-g48-g50-s25 | 0.1876 |
| monument2-s24 | 0.1867 |
| codex-pc-low-ab-s25 | 0.1862 |
| codex-odbior-g51-g53-s25 | 0.1855 |
| codex-odbior-g36-g38-s25 | 0.1809 |
| rut-far-s24 | 0.1795 |
| tykocin-plaza-s24 | 0.1789 |
| codex-b978-s25 | 0.1788 |
| codex-odbior-g21-s25 | 0.1751 |
| codex-backlog-r305-s25 | 0.1746 |
| codex-dash-items-s24 | 0.1738 |
| forest-height-s24 | 0.1729 |
| night-polish-s24 | 0.1723 |
| codex-g5-opor-s25 | 0.1716 |
| neon-tykocin-facades-s24 | 0.1716 |
| forest2-s24 | 0.1708 |

## game/Library w worktree

| Katalog | GB |
|---|---:|
| E:\kamion-wt\build12-s25 | 48.9421 |
| C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build | 18.8309 |
| C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a492e5af856a32ed3 | 2.8783 |
| C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a1e9a7a0a869fb425 | 0.5810 |

## Ograniczenia pomiaru

Brak lub błąd odczytu poniższych ścieżek.
- D:/kamion-archive
- D:/kamion-backup

## Usunięte przez rmwt po kontroli statusu, planu, procesów i scalenia

- codex-g97-b7305-s25 (D) 6.0810 GB
- codex-g97-b7301-s25 (D) 6.0789 GB
- codex-g96-b7213-s25 (D) 6.0789 GB
- codex-g101-b7713-s25 (D) 6.0789 GB
- codex-g101-b7711-s25 (D) 6.0807 GB
- codex-g101-b7710-s25 (D) 6.0836 GB
- codex-g101-b7707-s25 (D) 6.0789 GB
- codex-g99-b7515-s25 (C) 6.0787 GB
- codex-g99-b7514-s25 (C) 6.0829 GB
- codex-g99-b7513-s25 (C) 6.0787 GB
- codex-g99-b7512-s25 (C) 6.0782 GB
- codex-g99-b7511-s25 (C) 6.0786 GB
- codex-g97-b7307-s25 (C) 6.0810 GB
- codex-g97-b7306-s25 (C) 6.0789 GB
- codex-g97-b7304-s25 (C) 6.0810 GB
- codex-g97-b7303-s25 (C) 6.0789 GB
- codex-g97-b7302-s25 (C) 6.0789 GB
- codex-g96-b7215-s25 (C) 6.0794 GB
- codex-g96-b7214-s25 (C) 6.0811 GB

## Katalogi poza rejestrem

Pozostawiono chroniony tile-bialystok-dojlidy-gorne-s25. Innych osieroconych zwykłych katalogów nie stwierdzono.

## Cache i logi

Usunięto 76 ignorowanych plików cache (136002 B) w zakończonych zadaniach. Kontrola objęła .pytest_cache w korzeniu i __pycache__ w tests, scripts, tools i src. Pliki w usuniętych worktree ujęto w ich rozmiarach. Cztery niepuste Library należały do chronionych katalogów. Brak innych niepustych Library, Temp i obj w game w pomiarze. uv cache prune nie znalazł zbędnych wpisów. Brak cli-try*.log powyżej 50 MB. D:/kamion-archive i D:/kamion-backup nie istnieją.

## Niescalone gałęzie z exit= (212)

Stan względem main 52c05a7010. Kod zakończenia nie przesądza o odbiorze.

| Gałąź | Status | Worktree |
|---|---|---|
| codex-b092-s25 | exit=0 | brak pod tą nazwą |
| codex-b092fix-s25 | exit=0 | brak pod tą nazwą |
| codex-b103-s25 | exit=0 | brak pod tą nazwą |
| codex-b106-s25 | exit=0 | brak pod tą nazwą |
| codex-b113-s25 | exit=0 | brak pod tą nazwą |
| codex-b113fix-s25 | exit=0 | brak pod tą nazwą |
| codex-b116-s25 | exit=0 | brak pod tą nazwą |
| codex-b116fix-s25 | exit=0 | brak pod tą nazwą |
| codex-b131-s25 | exit=0 | brak pod tą nazwą |
| codex-b134-s25 | exit=0 | brak pod tą nazwą |
| codex-b135-s25 | exit=0 | brak pod tą nazwą |
| codex-b135fix-s25 | exit=0 | brak pod tą nazwą |
| codex-b136-s25 | exit=0 | brak pod tą nazwą |
| codex-b136fix-s25 | exit=0 | brak pod tą nazwą |
| codex-b137-s25 | exit=0 | brak pod tą nazwą |
| codex-b137fix-s25 | exit=0 | brak pod tą nazwą |
| codex-b138-s25 | exit=0 | brak pod tą nazwą |
| codex-b139-s25 | exit=0 | brak pod tą nazwą |
| codex-b141-s25 | exit=0 | brak pod tą nazwą |
| codex-b142-s25 | exit=0 | brak pod tą nazwą |
| codex-b144-s25 | exit=0 | brak pod tą nazwą |
| codex-b146-s25 | exit=0 | brak pod tą nazwą |
| codex-b147-s25 | exit=0 | brak pod tą nazwą |
| codex-b152-s25 | exit=0 | brak pod tą nazwą |
| codex-b153-s25 | exit=0 | brak pod tą nazwą |
| codex-b154-s25 | exit=0 | brak pod tą nazwą |
| codex-b155-s25 | exit=0 | brak pod tą nazwą |
| codex-b155fix-s25 | exit=0 | brak pod tą nazwą |
| codex-b156-s25 | exit=0 | brak pod tą nazwą |
| codex-b156fix-s25 | exit=0 | brak pod tą nazwą |
| codex-b157-s25 | exit=0 | brak pod tą nazwą |
| codex-b157fix-s25 | exit=0 | brak pod tą nazwą |
| codex-b158-s25 | exit=0 | brak pod tą nazwą |
| codex-b158fix-s25 | exit=0 | brak pod tą nazwą |
| codex-b162-s25 | exit=0 | brak pod tą nazwą |
| codex-b163-s25 | exit=0 | brak pod tą nazwą |
| codex-b165-s25 | exit=0 | brak pod tą nazwą |
| codex-b165fix-s25 | exit=0 | brak pod tą nazwą |
| codex-b167-s25 | exit=0 | brak pod tą nazwą |
| codex-b168-s25 | exit=0 | brak pod tą nazwą |
| codex-b169-s25 | exit=0 | brak pod tą nazwą |
| codex-b169fix-s25 | exit=0 | brak pod tą nazwą |
| codex-b170-s25 | exit=0 | brak pod tą nazwą |
| codex-b171-s25 | exit=0 | brak pod tą nazwą |
| codex-b171fix-s25 | exit=0 | brak pod tą nazwą |
| codex-b172-s25 | exit=0 | brak pod tą nazwą |
| codex-b173-s25 | exit=0 | brak pod tą nazwą |
| codex-b174-s25 | exit=0 | brak pod tą nazwą |
| codex-b175-s25 | exit=0 | brak pod tą nazwą |
| codex-b176-s25 | exit=0 | brak pod tą nazwą |
| codex-b177-s25 | exit=0 | brak pod tą nazwą |
| codex-b181-s25 | exit=0 | brak pod tą nazwą |
| codex-b186-s25 | exit=0 | brak pod tą nazwą |
| codex-b188-s25 | exit=0 | brak pod tą nazwą |
| codex-b189-s25 | exit=0 | brak pod tą nazwą |
| codex-b189fix-s25 | exit=0 | brak pod tą nazwą |
| codex-b190-s25 | exit=0 | brak pod tą nazwą |
| codex-b191-s25 | exit=0 | brak pod tą nazwą |
| codex-b192-s25 | exit=0 | brak pod tą nazwą |
| codex-b193-s25 | exit=0 | brak pod tą nazwą |
| codex-b194-s25 | exit=0 | brak pod tą nazwą |
| codex-b195-s25 | exit=0 | brak pod tą nazwą |
| codex-b195fix-s25 | exit=0 | brak pod tą nazwą |
| codex-b196-s25 | exit=0 | brak pod tą nazwą |
| codex-b197-s25 | exit=0 | brak pod tą nazwą |
| codex-b198-s25 | exit=0 | brak pod tą nazwą |
| codex-b199-s25 | exit=0 | brak pod tą nazwą |
| codex-b199fix-s25 | exit=0 | brak pod tą nazwą |
| codex-b200-s25 | exit=0 | brak pod tą nazwą |
| codex-b201-s25 | exit=0 | brak pod tą nazwą |
| codex-b206-s25 | exit=0 | brak pod tą nazwą |
| codex-b207-s25 | exit=0 | brak pod tą nazwą |
| codex-b208-s25 | exit=0 | brak pod tą nazwą |
| codex-b209-s25 | exit=0 | brak pod tą nazwą |
| codex-b210-s25 | exit=0 | brak pod tą nazwą |
| codex-b211-s25 | exit=0 | brak pod tą nazwą |
| codex-b212-s25 | exit=0 | brak pod tą nazwą |
| codex-b213-s25 | exit=0 | brak pod tą nazwą |
| codex-b229-s25 | exit=0 | brak pod tą nazwą |
| codex-b231-s25 | exit=0 | brak pod tą nazwą |
| codex-b234-s25 | exit=0 | brak pod tą nazwą |
| codex-b239-s25 | exit=0 | brak pod tą nazwą |
| codex-b240-s25 | exit=0 | brak pod tą nazwą |
| codex-b241-s25 | exit=0 | brak pod tą nazwą |
| codex-b243-s25 | exit=0 | brak pod tą nazwą |
| codex-b246-s25 | exit=0 | brak pod tą nazwą |
| codex-b247-s25 | exit=0 | brak pod tą nazwą |
| codex-b249-s25 | exit=0 | brak pod tą nazwą |
| codex-b250-s25 | exit=0 | brak pod tą nazwą |
| codex-b252-s25 | exit=0 | brak pod tą nazwą |
| codex-b254-s25 | exit=0 | brak pod tą nazwą |
| codex-b255-s25 | exit=0 | brak pod tą nazwą |
| codex-b256-s25 | exit=0 | brak pod tą nazwą |
| codex-b257-s25 | exit=0 | brak pod tą nazwą |
| codex-b258-s25 | exit=0 | brak pod tą nazwą |
| codex-b259-s25 | exit=0 | brak pod tą nazwą |
| codex-b260-s25 | exit=0 | brak pod tą nazwą |
| codex-b261-s25 | exit=0 | brak pod tą nazwą |
| codex-b262-s25 | exit=0 | brak pod tą nazwą |
| codex-b263-s25 | exit=0 | brak pod tą nazwą |
| codex-b264-s25 | exit=0 | brak pod tą nazwą |
| codex-b266-s25 | exit=0 | brak pod tą nazwą |
| codex-b267-s25 | exit=0 | brak pod tą nazwą |
| codex-b268-s25 | exit=0 | brak pod tą nazwą |
| codex-b269-s25 | exit=0 | brak pod tą nazwą |
| codex-b270-s25 | exit=0 | brak pod tą nazwą |
| codex-b271-s25 | exit=0 | brak pod tą nazwą |
| codex-b272-s25 | exit=0 | brak pod tą nazwą |
| codex-b455-s25 | exit=0 | brak pod tą nazwą |
| codex-b549-s25 | exit=0 | brak pod tą nazwą |
| codex-b551-s25 | exit=0 | brak pod tą nazwą |
| codex-b556-s25 | exit=0 | brak pod tą nazwą |
| codex-g102-b7801-s25 | exit=0 | C: |
| codex-g102-b7802-s25 | exit=0 | C: |
| codex-g102-b7803-s25 | exit=0 | C: |
| codex-g102-b7804-s25 | exit=0 | C: |
| codex-g102-b7805-s25 | exit=0 | C: |
| codex-g102-b7806-s25 | exit=0 | C: |
| codex-g102-b7807-s25 | exit=0 | C: |
| codex-g102-b7808-s25 | exit=0 | C: |
| codex-g102-b7809-s25 | exit=0 | C: |
| codex-g102-b7810-s25 | exit=0 | C: |
| codex-g102-b7811-s25 | exit=0 | C: |
| codex-g102-b7812-s25 | exit=0 | C: |
| codex-g102-b7813-s25 | exit=0 | C: |
| codex-g102-b7814-s25 | exit=0 | C: |
| codex-g102-b7815-s25 | exit=0 | C: |
| codex-g103-b7901-s25 | exit=0 | D: |
| codex-g103-b7902-s25 | exit=0 | D: |
| codex-g103-b7903-s25 | exit=0 | C: |
| codex-g103-b7904-s25 | exit=0 | D: |
| codex-g103-b7905-s25 | exit=0 | C: |
| codex-g103-b7906-s25 | exit=0 | D: |
| codex-g103-b7907-s25 | exit=0 | D: |
| codex-g103-b7908-s25 | exit=0 | C: |
| codex-g103-b7909-s25 | exit=0 | D: |
| codex-g103-b7910-s25 | exit=0 | C: |
| codex-g103-b7911-s25 | exit=0 | D: |
| codex-g103-b7912-s25 | exit=0 | C: |
| codex-g11-polskie-nazwy-s25 | exit=0 | E: |
| codex-g50-b2609-s25 | exit=0 | C: |
| codex-g51-b2701-s25 | exit=0 | C: |
| codex-g51-b2702-s25 | exit=0 | C: |
| codex-g51-b2715-s25 | exit=0 | C: |
| codex-g54-b3001-s25 | exit=0 | C: |
| codex-g56-b3201-s25 | exit=0 | D: |
| codex-g56-b3207-s25 | exit=0 | C: |
| codex-g56-b3210-s25 | exit=0 | C: |
| codex-g56-b3214-s25 | exit=0 | C: |
| codex-g63-b3903-s25 | exit=0 | C: |
| codex-g63-b3907-s25 | exit=0 | C: |
| codex-g70-b4614-s25 | exit=0 | C: |
| codex-g71-b4703-s25 | exit=0 | E: |
| codex-g80-b5601-s25 | exit=0 | C: |
| codex-g91-b6703-s25 | exit=0 | D: |
| codex-g97-b7308-s25 | exit=0 | C: |
| codex-g97-b7309-s25 | exit=0 | D: |
| codex-g97-b7310-s25 | exit=0 | C: |
| codex-g97-b7311-s25 | exit=0 | C: |
| codex-g97-b7312-s25 | exit=0 | C: |
| codex-g97-b7313-s25 | exit=0 | D: |
| codex-g97-b7314-s25 | exit=0 | C: |
| codex-g97-b7315-s25 | exit=0 | C: |
| codex-game-triage103-s25 | exit=0 | D: |
| codex-game-triage104-s25 | exit=0 | C: |
| codex-game-triage105-s25 | exit=0 | C: |
| codex-game-triage106-s25 | exit=0 | D: |
| codex-game-triage107-s25 | exit=0 | C: |
| codex-game-triage108-s25 | exit=0 | D: |
| codex-podlasie-produkty13-s25 | exit=0 | E: |
| codex-podlasie-produkty15-s25 | exit=0 | E: |
| codex-podlasie-produkty16-s25 | exit=0 | D: |
| codex-podlasie-produkty17-s25 | exit=0 | E: |
| codex-podlasie-produkty18-s25 | exit=0 | D: |
| codex-podlasie-produkty19-s25 | exit=0 | C: |
| codex-podlasie-produkty20-s25 | exit=0 | D: |
| codex-podlasie-produkty21-s25 | exit=0 | C: |
| codex-podlasie-produkty22-s25 | exit=0 | C: |
| codex-podlasie-produkty23-s25 | exit=0 | C: |
| codex-podlasie-produkty24-s25 | exit=0 | C: |
| codex-podlasie-produkty25-s25 | exit=0 | C: |
| codex-podlasie-produkty26-s25 | exit=0 | C: |
| codex-podlasie-produkty27-s25 | exit=0 | E: |
| codex-podlasie-produkty28-s25 | exit=0 | C: |
| codex-podlasie-produkty29-s25 | exit=0 | E: |
| codex-podlasie-produkty30-s25 | exit=0 | C: |
| codex-podlasie-produkty31-s25 | exit=0 | D: |
| codex-podlasie-produkty32-s25 | exit=0 | C: |
| codex-podlasie-produkty33-s25 | exit=0 | C: |
| codex-podlasie-produkty4-s25 | exit=0 | C: |
| codex-podlasie-produkty5-s25 | exit=0 | C: |
| codex-podlasie-produkty6-s25 | exit=0 | C: |
| codex-podlasie-produkty8-s25 | exit=0 | C: |
| codex-podlasie-produkty9-s25 | exit=0 | C: |
| codex-post12-integ-s25 | exit=0 | brak pod tą nazwą |
| codex-post12-integ2-s25 | exit=0 | brak pod tą nazwą |
| codex-post12-integ3-s25 | exit=0 | D: |
| codex-post12-integ4-s25 | exit=0 | D: |
| mistral-review-integration2-s25 | exit=0 | brak pod tą nazwą |
| mistral-review-w20-vqa-s25 | exit=0 | brak pod tą nazwą |
| tile-podlaskie-062-099-r2-s25 | exit=0 | C: |
| tile-podlaskie-062-099-s25 | exit=0 | C: |
| tile-podlaskie-063-107-r2-s25 | exit=0 | D: |
| tile-podlaskie-067-106-r2-s25 | exit=0 | D: |
| tile-podlaskie-068-116-s25 | exit=0 | C: |
| tile-podlaskie-069-118-s25 | exit=0 | C: |
| tile-podlaskie-079-085-r2-s25 | exit=0 | D: |
| tile-podlaskie-088-151-s25 | exit=0 | C: |
| tile-podlaskie-089-153-s25 | exit=0 | E: |
| tile-podlaskie-090-138-s25 | exit=0 | C: |
| tile-podlaskie-091-136-s25 | exit=0 | E: |
| tile-podlaskie-104-151-r2-s25 | exit=0 | C: |
