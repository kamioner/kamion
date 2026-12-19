# Porządki na dyskach 18–19.12.2026

## Bilans 2026-12-19T02:46:33

Usunięto 96 worktree. Gałęzie zachowano. Lista niescalonych obejmuje 60 zakończonych zleceń z zarejestrowanym worktree poza wyłączeniami, względem main a259c23303.

| Dysk | Wolne przed GB | Wolne po GB | Zmiana netto GB | Worktree | Usunięte logicznie GB |
|---|---:|---:|---:|---:|---:|
| C | 176,320 | 285,441 | 109,121 | 55 | 333,579 |
| D | 174,419 | 70,686 | -103,733 | 27 | 163,814 |
| E | 168,585 | 178,721 | 10,136 | 14 | 84,848 |

Pierwszy odczyt wolnego miejsca w bajtach wyniósł C 176320401408, D 174418956288, E 168584876032. W trakcie pomiaru liczba wpisów Git wzrosła ze 114 do 123. Zmiany wolnego miejsca obejmują równoległe zadania.

Rozmiary logiczne pomijają punkty ponownej analizy i katalogi wyłączone przez lidera. Aliasy z .claude/worktrees są rozliczane na dysku docelowym, w tym C:\kamion-wt. GB oznacza 10⁹ bajtów.

## Usunięte worktree po kontroli scalenia i próbie rmwt

- D:\kamion-wt\codex-g85-b6109-s25 | 6059599305 B | exit=0 2026-12-18T20:21:03
- D:\kamion-wt\codex-g85-b6115-s25 | 6059598739 B | exit=0 2026-12-18T20:42:11
- D:\kamion-wt\codex-g86-b6202-s25 | 6060061166 B | exit=0 2026-12-18T20:44:20
- D:\kamion-wt\codex-g88-b6415-s25 | 6060890217 B | exit=0 2026-12-18T21:44:39
- C:\kamion-wt\codex-g82-b5804-s25 | 6060669494 B | exit=0 2026-12-18T21:53:27
- C:\kamion-wt\codex-g85-b6107-s25 | 6059445453 B | exit=0 2026-12-18T20:18:22
- C:\kamion-wt\codex-g85-b6108-s25 | 6059598980 B | exit=0 2026-12-18T20:20:02
- C:\kamion-wt\codex-g85-b6113-s25 | 6059600057 B | exit=0 2026-12-18T20:37:52
- C:\kamion-wt\codex-g85-b6114-s25 | 6059598789 B | exit=0 2026-12-18T20:40:28
- C:\kamion-wt\codex-g86-b6201-s25 | 6060056466 B | exit=0 2026-12-18T20:42:55
- C:\kamion-wt\codex-g86-b6203-s25 | 6060058222 B | exit=0 2026-12-18T20:46:10
- C:\kamion-wt\codex-g86-b6204-s25 | 6060564695 B | exit=0 2026-12-18T20:47:23
- C:\kamion-wt\codex-g86-b6205-s25 | 6059728770 B | exit=0 2026-12-18T20:48:27
- C:\kamion-wt\codex-g86-b6206-s25 | 6059599554 B | exit=0 2026-12-18T20:49:20
- C:\kamion-wt\codex-g86-b6207-s25 | 6060056848 B | exit=0 2026-12-18T20:50:18
- C:\kamion-wt\codex-g86-b6208-s25 | 6060052469 B | exit=0 2026-12-18T20:51:42
- C:\kamion-wt\codex-g86-b6209-s25 | 6060062748 B | exit=0 2026-12-18T20:52:49
- C:\kamion-wt\codex-g86-b6210-s25 | 6060060940 B | exit=0 2026-12-18T20:54:12
- C:\kamion-wt\codex-g86-b6211-s25 | 6059591915 B | exit=0 2026-12-18T20:55:06
- C:\kamion-wt\codex-g86-b6212-s25 | 6064363777 B | exit=0 2026-12-18T20:57:31
- C:\kamion-wt\codex-g86-b6213-s25 | 6059599593 B | exit=0 2026-12-18T20:58:25
- C:\kamion-wt\codex-g86-b6214-s25 | 6061342793 B | exit=0 2026-12-18T20:59:32
- C:\kamion-wt\codex-g86-b6215-s25 | 6060054510 B | exit=0 2026-12-18T21:01:12
- C:\kamion-wt\codex-g87-b6301-s25 | 6060061005 B | exit=0 2026-12-18T21:05:15
- C:\kamion-wt\codex-g87-b6302-s25 | 6061686149 B | exit=0 2026-12-18T21:03:12
- C:\kamion-wt\codex-g87-b6303-s25 | 6059597516 B | exit=0 2026-12-18T21:08:30
- C:\kamion-wt\codex-g87-b6304-s25 | 6060072421 B | exit=0 2026-12-18T21:04:51
- C:\kamion-wt\codex-g87-b6305-s25 | 6060073849 B | exit=0 2026-12-18T21:05:47
- C:\kamion-wt\codex-g87-b6306-s25 | 6059592166 B | exit=0 2026-12-18T21:06:41
- C:\kamion-wt\codex-g87-b6307-s25 | 6060059109 B | exit=0 2026-12-18T21:07:38
- C:\kamion-wt\codex-g87-b6308-s25 | 6060058556 B | exit=0 2026-12-18T21:08:25
- C:\kamion-wt\codex-g87-b6309-s25 | 6060067098 B | exit=0 2026-12-18T21:09:42
- C:\kamion-wt\codex-g87-b6310-s25 | 6059599624 B | exit=0 2026-12-18T21:10:29
- C:\kamion-wt\codex-g87-b6311-s25 | 6060059304 B | exit=0 2026-12-18T21:11:06
- C:\kamion-wt\codex-g87-b6312-s25 | 6059601026 B | exit=0 2026-12-18T21:12:19
- C:\kamion-wt\codex-g87-b6313-s25 | 6060064336 B | exit=0 2026-12-18T21:13:08
- C:\kamion-wt\codex-g87-b6314-s25 | 6060058516 B | exit=0 2026-12-18T21:14:21
- C:\kamion-wt\codex-g87-b6315-s25 | 6059600170 B | exit=0 2026-12-18T21:14:49
- C:\kamion-wt\codex-g88-b6401-s25 | 6060059518 B | exit=0 2026-12-18T21:15:45
- C:\kamion-wt\codex-g88-b6402-s25 | 6059598665 B | exit=0 2026-12-18T21:17:06
- C:\kamion-wt\codex-g88-b6403-s25 | 6059598199 B | exit=0 2026-12-18T21:18:19
- C:\kamion-wt\codex-g88-b6404-s25 | 6060062283 B | exit=0 2026-12-18T21:18:56
- C:\kamion-wt\codex-g88-b6405-s25 | 6059599062 B | exit=0 2026-12-18T21:19:39
- C:\kamion-wt\codex-g88-b6406-s25 | 6060072084 B | exit=0 2026-12-18T21:20:46
- C:\kamion-wt\codex-g88-b6407-s25 | 6059598019 B | exit=0 2026-12-18T21:21:29
- C:\kamion-wt\codex-g88-b6408-s25 | 6061691520 B | exit=0 2026-12-18T21:23:28
- C:\kamion-wt\codex-g88-b6412-s25 | 6059599533 B | exit=0 2026-12-18T21:41:18
- C:\kamion-wt\codex-g88-b6413-s25 | 6061496207 B | exit=0 2026-12-18T21:42:57
- C:\kamion-wt\codex-g88-b6414-s25 | 6061852117 B | exit=0 2026-12-18T21:43:32
- C:\kamion-wt\codex-podlasie-prep6-s25 | 6290755892 B | exit=0 2026-12-18T21:29:24
- D:\kamion-wt\codex-g82-b5814-s25 | 6065059288 B | exit=0 2026-12-18T22:39:37
- D:\kamion-wt\codex-g83-b5901-s25 | 6062351581 B | exit=0 2026-12-18T22:42:32
- D:\kamion-wt\codex-g83-b5909-s25 | 6060378317 B | exit=0 2026-12-18T22:56:01
- D:\kamion-wt\codex-g83-b5911-s25 | 6062396741 B | exit=0 2026-12-18T22:57:16
- D:\kamion-wt\codex-g83-b5915-s25 | 6065061192 B | exit=0 2026-12-18T23:00:03
- C:\kamion-wt\codex-g82-b5813-s25 | 6060292688 B | exit=0 2026-12-18T22:37:35
- C:\kamion-wt\codex-g82-b5815-s25 | 6060293293 B | exit=0 2026-12-18T22:41:17
- C:\kamion-wt\codex-g83-b5907-s25 | 6062373938 B | exit=0 2026-12-18T22:55:03
- C:\kamion-wt\codex-g83-b5908-s25 | 6060357886 B | exit=0 2026-12-18T22:55:46
- C:\kamion-wt\codex-g83-b5910-s25 | 6062394457 B | exit=0 2026-12-18T22:56:48
- C:\kamion-wt\codex-g83-b5912-s25 | 6062057872 B | exit=0 2026-12-18T22:58:05
- E:\kamion-wt\codex-g85-b6104-s25 | 6059538160 B | exit=0 2026-12-18T20:17:48
- E:\kamion-wt\codex-g85-b6105-s25 | 6059073281 B | exit=0 2026-12-18T20:20:53
- E:\kamion-wt\codex-g85-b6106-s25 | 6059072686 B | exit=0 2026-12-18T20:21:26
- E:\kamion-wt\codex-g85-b6110-s25 | 6061688311 B | exit=0 2026-12-18T20:36:49
- E:\kamion-wt\codex-g85-b6111-s25 | 6060568288 B | exit=0 2026-12-18T20:40:49
- E:\kamion-wt\codex-g85-b6112-s25 | 6059599790 B | exit=0 2026-12-18T20:42:07
- E:\kamion-wt\codex-g88-b6410-s25 | 6060057671 B | exit=0 2026-12-18T21:45:56
- E:\kamion-wt\codex-g88-b6411-s25 | 6060573159 B | exit=0 2026-12-18T21:47:20
- D:\kamion-wt\codex-g89-b6505-s25 | 6069426019 B | exit=0 2026-12-19T00:59:09
- D:\kamion-wt\codex-g89-b6508-s25 | 6071511085 B | exit=0 2026-12-19T01:01:34
- D:\kamion-wt\codex-g89-b6509-s25 | 6069890840 B | exit=0 2026-12-19T01:02:45
- D:\kamion-wt\codex-g89-b6510-s25 | 6070389954 B | exit=0 2026-12-19T01:03:28
- D:\kamion-wt\codex-g89-b6514-s25 | 6069426765 B | exit=0 2026-12-19T01:06:07
- D:\kamion-wt\codex-g90-b6601-s25 | 6069422886 B | exit=0 2026-12-19T01:07:21
- D:\kamion-wt\codex-g90-b6604-s25 | 6071504189 B | exit=0 2026-12-19T01:10:04
- D:\kamion-wt\codex-g90-b6605-s25 | 6071569295 B | exit=0 2026-12-19T01:10:59
- D:\kamion-wt\codex-g90-b6606-s25 | 6069424431 B | exit=0 2026-12-19T01:11:18
- D:\kamion-wt\codex-g90-b6607-s25 | 6069416810 B | exit=0 2026-12-19T01:14:09
- D:\kamion-wt\codex-g90-b6608-s25 | 6070397874 B | exit=0 2026-12-19T01:13:00
- D:\kamion-wt\codex-g90-b6610-s25 | 6069424670 B | exit=0 2026-12-19T01:14:15
- D:\kamion-wt\codex-g90-b6612-s25 | 6069565949 B | exit=0 2026-12-19T01:15:30
- D:\kamion-wt\codex-g92-b6801-s25 | 6069425609 B | exit=0 2026-12-19T01:20:35
- D:\kamion-wt\codex-game-triage90-s25 | 6069457816 B | exit=0 2026-12-19T00:45:05
- D:\kamion-wt\codex-game-triage92-s25 | 6069458428 B | exit=0 2026-12-19T00:52:05
- D:\kamion-wt\codex-game-triage93-s25 | 6069456802 B | exit=0 2026-12-19T00:53:59
- D:\kamion-wt\codex-game-triage94-s25 | 6069414855 B | exit=0 2026-12-19T00:54:25
- C:\kamion-wt\codex-g90-b6603-s25 | 6069899144 B | exit=0 2026-12-19T01:09:24
- C:\kamion-wt\codex-g90-b6611-s25 | 6071517686 B | exit=0 2026-12-19T01:15:27
- C:\kamion-wt\codex-g90-b6614-s25 | 6071496641 B | exit=0 2026-12-19T01:16:57
- E:\kamion-wt\codex-g82-b5809-s25 | 6060201819 B | exit=0 2026-12-18T22:38:59
- E:\kamion-wt\codex-g82-b5811-s25 | 6061168341 B | exit=0 2026-12-18T22:46:15
- E:\kamion-wt\codex-g82-b5812-s25 | 6062294791 B | exit=0 2026-12-18T22:47:18
- E:\kamion-wt\codex-g83-b5906-s25 | 6060293420 B | exit=0 2026-12-18T23:30:57
- E:\kamion-wt\codex-g83-b5913-s25 | 6062390151 B | exit=0 2026-12-18T23:47:25
- E:\kamion-wt\codex-g83-b5914-s25 | 6061282535 B | exit=0 2026-12-18T23:48:07

## Pomiary przed usuwaniem

Inwentaryzacja przebiegała etapami. Uzupełniłem ją pomiarami bezpośrednio przed usunięciem, bo część ścieżek zniknęła w trakcie skanowania. Ranking dotyczy zmierzonych katalogów. Współdzielone pliki z twardymi dowiązaniami mogą być policzone wielokrotnie.

### C:\Users\matma\Documents\Claude\kamion\.claude\worktrees

- codex-g56-b3210-s25 — 5821965227 B
- codex-g56-b3207-s25 — 5821964388 B
- codex-g56-b3214-s25 — 5821960578 B
- codex-g54-b3001-s25 — 5793643900 B
- codex-g51-b2715-s25 — 5779464480 B
- codex-g51-b2702-s25 — 5779458975 B
- codex-g51-b2701-s25 — 5779453990 B
- codex-g50-b2609-s25 — 5779375280 B
- codex-podlasie-produkty5-s25 — 5778467244 B
- codex-podlasie-produkty4-s25 — 5778466102 B
- codex-podlasie-produkty8-s25 — 5778447346 B
- codex-podlasie-produkty9-s25 — 5778446602 B
- codex-podlasie-produkty6-s25 — 5778436812 B

### D:\kamion-wt

- codex-g90-b6605-s25 — 6071569295 B
- codex-g89-b6508-s25 — 6071511085 B
- codex-g90-b6604-s25 — 6071504189 B
- codex-g90-b6608-s25 — 6070397874 B
- codex-g89-b6510-s25 — 6070389954 B
- codex-g89-b6509-s25 — 6069890840 B
- codex-g90-b6612-s25 — 6069565949 B
- codex-game-triage92-s25 — 6069458428 B
- codex-game-triage90-s25 — 6069457816 B
- codex-game-triage93-s25 — 6069456802 B
- codex-g89-b6514-s25 — 6069426765 B
- codex-g89-b6505-s25 — 6069426019 B
- codex-g92-b6801-s25 — 6069425609 B
- codex-g90-b6610-s25 — 6069424670 B
- codex-g90-b6606-s25 — 6069424431 B
- codex-g90-b6601-s25 — 6069422886 B
- codex-g90-b6607-s25 — 6069416810 B
- codex-game-triage94-s25 — 6069414855 B
- codex-g83-b5915-s25 — 6065061192 B
- codex-g82-b5814-s25 — 6065059288 B
- codex-g83-b5911-s25 — 6062396741 B
- codex-g83-b5901-s25 — 6062351581 B
- codex-g88-b6415-s25 — 6060890217 B
- codex-g83-b5909-s25 — 6060378317 B
- codex-g86-b6202-s25 — 6060061166 B
- codex-g85-b6109-s25 — 6059599305 B
- codex-g85-b6115-s25 — 6059598739 B
- codex-podlasie-produkty20-s25 — 5916022995 B
- codex-podlasie-produkty18-s25 — 5905037665 B
- codex-podlasie-produkty16-s25 — 5863996723 B

### E:\kamion-wt

- codex-podlasie-produkty27-s25 — 8518407701 B
- codex-g82-b5801-s25 — 6062080263 B
- codex-g85-b6110-s25 — 6061688311 B
- codex-g88-b6411-s25 — 6060573159 B
- codex-g85-b6111-s25 — 6060568288 B
- codex-g88-b6410-s25 — 6060057671 B
- codex-g85-b6112-s25 — 6059599790 B
- codex-g85-b6104-s25 — 6059538160 B
- codex-g85-b6105-s25 — 6059073281 B
- codex-g85-b6106-s25 — 6059072686 B
- codex-g71-b4703-s25 — 5991963531 B
- codex-podlasie-produkty17-s25 — 5878404419 B
- codex-podlasie-produkty15-s25 — 5870818067 B
- codex-podlasie-produkty13-s25 — 5815764666 B
- codex-g11-polskie-nazwy-s25 — 4949317221 B
- codex-g82-b5803-s25 — 4903683096 B
- codex-g82-b5802-s25 — 4903638814 B
- codex-g88-b6409-s25 — 1586959261 B

### C:\kamion-wt

- codex-podlasie-prep6-s25 — 6290755892 B
- codex-g90-b6611-s25 — 6071517686 B
- codex-g90-b6614-s25 — 6071496641 B
- codex-g90-b6603-s25 — 6069899144 B
- codex-g86-b6212-s25 — 6064363777 B
- codex-g83-b5910-s25 — 6062394457 B
- codex-g83-b5907-s25 — 6062373938 B
- codex-g83-b5912-s25 — 6062057872 B
- codex-g88-b6414-s25 — 6061852117 B
- codex-g88-b6408-s25 — 6061691520 B
- codex-g87-b6302-s25 — 6061686149 B
- codex-g88-b6413-s25 — 6061496207 B
- codex-g86-b6214-s25 — 6061342793 B
- codex-g82-b5804-s25 — 6060669494 B
- codex-g86-b6204-s25 — 6060564695 B
- codex-g83-b5908-s25 — 6060357886 B
- codex-g82-b5815-s25 — 6060293293 B
- codex-g82-b5813-s25 — 6060292688 B
- codex-g87-b6305-s25 — 6060073849 B
- codex-g87-b6304-s25 — 6060072421 B
- codex-g88-b6406-s25 — 6060072084 B
- codex-g87-b6309-s25 — 6060067098 B
- codex-g87-b6313-s25 — 6060064336 B
- codex-g86-b6209-s25 — 6060062748 B
- codex-g88-b6404-s25 — 6060062283 B
- codex-g87-b6301-s25 — 6060061005 B
- codex-g86-b6210-s25 — 6060060940 B
- codex-g88-b6401-s25 — 6060059518 B
- codex-g87-b6311-s25 — 6060059304 B
- codex-g87-b6307-s25 — 6060059109 B

### 30 największych katalogów artifacts

- lead-s25 — 347942004 B
- codex-truck-merge-s25 — 208673016 B
- neon-paving-s24-out — 206379960 B
- fields2-s24 — 206299015 B
- codex-odbior-g39-g41-s25 — 202977956 B
- neon-farfield-s24 — 198531550 B
- codex-b268-s25 — 197774293 B
- codex-odbior-g45-g47-s25 — 195728315 B
- codex-b975-s25 — 192484708 B
- codex-odbior-g42-g44-s25 — 188812201 B
- codex-odbior-g48-g50-s25 — 187588295 B
- monument2-s24 — 186736383 B
- codex-pc-low-ab-s25 — 186196232 B
- codex-odbior-g51-g53-s25 — 185509156 B
- codex-odbior-g36-g38-s25 — 180890447 B
- rut-far-s24 — 179462662 B
- tykocin-plaza-s24 — 178892185 B
- codex-b978-s25 — 178779649 B
- codex-odbior-g21-s25 — 175055351 B
- codex-backlog-r305-s25 — 174603901 B
- codex-dash-items-s24 — 173781149 B
- forest-height-s24 — 172929424 B
- night-polish-s24 — 172330530 B
- codex-g5-opor-s25 — 171589777 B
- neon-tykocin-facades-s24 — 171577099 B
- forest2-s24 — 170834746 B
- neon-bales-s24 — 170500730 B
- odbior-bialystok-dojlidy-izabelin-s25 — 170070757 B
- codex-b073-tyre-s25 — 168275273 B
- codex-low-trees-s25 — 166264145 B

Nie znaleziono plików game/Library ani cli-try*.log powyżej 50 MB w skanie. Brak D:\kamion-archive i D:\kamion-backup. Plików /tmp/p i /tmp/p2 nie było w lokalizacji Git Bash podczas pierwszej kontroli. Sprawdzano także C:\tmp oraz obie listy lead-s25.

## Zakres i decyzje lidera

Ostatnią listę kandydatów zamknięto 19.12 o 01:42. Równolegle działał inny rmwt.ps1. Pominięto znikające ścieżki, w tym codex-g92-b6802-s25. Po git worktree prune nie stwierdzono trwałych osieroconych katalogów w kontrolowanej serii. Dodatkowe sześć pomiarów E z ostatniej serii podano w wykazie usunięć poza pierwotnym rankingiem.
Automatyczna kontrola odrzuciła rekurencyjne usunięcie czterech .pytest_cache po 7158 B (blocked by policy). Globalny cache uv znajduje się poza repo. Nie zmieniano gry, nie uruchamiano Unity, visual-qa ani testów GIS.
Lider może scalić zaakceptowane wyniki poniżej i uruchomić jedną kolejną kontrolę po zakończeniu bieżących zleceń. Warto ustalić jednego wykonawcę rmwt i zdecydować o osobnym uv cache prune poza repo.

## Niescalone zakończone zlecenia

- codex-g11-polskie-nazwy-s25 — exit=0 2026-12-12T14:57:09
- codex-g50-b2609-s25 — exit=0 2026-12-17T08:10:21
- codex-g51-b2701-s25 — exit=0 2026-12-17T08:25:46
- codex-g51-b2702-s25 — exit=0 2026-12-17T08:26:31
- codex-g51-b2715-s25 — exit=0 2026-12-17T08:36:45
- codex-g54-b3001-s25 — exit=0 2026-12-17T11:27:53
- codex-g56-b3201-s25 — exit=0 2026-12-17T14:30:01
- codex-g56-b3207-s25 — exit=0 2026-12-17T14:43:14
- codex-g56-b3210-s25 — exit=0 2026-12-17T14:46:15
- codex-g56-b3214-s25 — exit=0 2026-12-17T14:49:19
- codex-g63-b3903-s25 — exit=0 2026-12-17T23:10:03
- codex-g63-b3907-s25 — exit=0 2026-12-17T23:15:37
- codex-g70-b4614-s25 — exit=0 2026-12-18T11:08:50
- codex-g71-b4703-s25 — exit=0 2026-12-18T11:33:42
- codex-g80-b5601-s25 — exit=0 2026-12-18T18:57:10
- codex-g91-b6701-s25 — exit=0 2026-12-19T02:24:14
- codex-g91-b6702-s25 — exit=0 2026-12-19T02:24:59
- codex-g91-b6703-s25 — exit=0 2026-12-19T02:25:38
- codex-g91-b6704-s25 — exit=0 2026-12-19T02:26:33
- codex-g91-b6705-s25 — exit=0 2026-12-19T02:27:07
- codex-g91-b6706-s25 — exit=0 2026-12-19T02:28:12
- codex-g91-b6707-s25 — exit=0 2026-12-19T02:29:09
- codex-g91-b6708-s25 — exit=0 2026-12-19T02:30:16
- codex-g91-b6709-s25 — exit=0 2026-12-19T02:30:54
- codex-g91-b6710-s25 — exit=0 2026-12-19T02:31:36
- codex-g91-b6711-s25 — exit=0 2026-12-19T02:32:26
- codex-g91-b6712-s25 — exit=0 2026-12-19T02:33:00
- codex-g91-b6713-s25 — exit=0 2026-12-19T02:33:34
- codex-g91-b6714-s25 — exit=0 2026-12-19T02:34:32
- codex-g91-b6715-s25 — exit=0 2026-12-19T02:35:44
- codex-g98-b7410-s25 — exit=0 2026-12-19T02:19:31
- codex-g98-b7411-s25 — exit=0 2026-12-19T02:20:15
- codex-g98-b7412-s25 — exit=0 2026-12-19T02:20:54
- codex-g98-b7413-s25 — exit=0 2026-12-19T02:21:19
- codex-g98-b7414-s25 — exit=0 2026-12-19T02:22:20
- codex-g98-b7415-s25 — exit=0 2026-12-19T02:23:49
- codex-podlasie-produkty13-s25 — exit=0 2026-12-17T15:36:41
- codex-podlasie-produkty15-s25 — exit=0 2026-12-17T21:12:30
- codex-podlasie-produkty16-s25 — exit=0 2026-12-18T00:03:23
- codex-podlasie-produkty17-s25 — exit=0 2026-12-18T01:18:50
- codex-podlasie-produkty18-s25 — exit=0 2026-12-18T01:29:43
- codex-podlasie-produkty19-s25 — exit=0 2026-12-18T02:10:53
- codex-podlasie-produkty20-s25 — exit=0 2026-12-18T03:27:44
- codex-podlasie-produkty21-s25 — exit=0 2026-12-18T06:22:54
- codex-podlasie-produkty22-s25 — exit=0 2026-12-18T09:24:03
- codex-podlasie-produkty23-s25 — exit=0 2026-12-18T12:25:33
- codex-podlasie-produkty24-s25 — exit=0 2026-12-18T13:33:14
- codex-podlasie-produkty25-s25 — exit=0 2026-12-18T14:31:55
- codex-podlasie-produkty26-s25 — exit=0 2026-12-18T15:56:47
- codex-podlasie-produkty27-s25 — exit=0 2026-12-18T18:38:55
- codex-podlasie-produkty28-s25 — exit=0 2026-12-18T19:49:53
- codex-podlasie-produkty29-s25 — exit=0 2026-12-19T01:25:33
- codex-podlasie-produkty30-s25 — exit=0 2026-12-19T01:05:30
- codex-podlasie-produkty4-s25 — exit=0 2026-12-17T06:44:34
- codex-podlasie-produkty5-s25 — exit=0 2026-12-17T06:45:35
- codex-podlasie-produkty6-s25 — exit=0 2026-12-17T06:44:38
- codex-podlasie-produkty8-s25 — exit=0 2026-12-17T06:46:59
- codex-podlasie-produkty9-s25 — exit=0 2026-12-17T06:47:30
- codex-post12-integ3-s25 — exit=0 2026-12-04T03:30:48
- codex-post12-integ4-s25 — exit=0 2026-12-04T05:34:49
