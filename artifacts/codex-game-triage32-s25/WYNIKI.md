# Fala 32 · codex-game-triage32-s25

Baza 25e300746 jest wspólnym przodkiem gałęzi zadania i main. Z 42 pozycji BACKLOG-S28 po 11 scaleniach fali 31 zostało 31. Przygotowano 10 kart, pozostaje 21. Jest pełna fala, więc nie proponuję jeszcze S29.

## Start i kolejność przeglądu

Wszystkie można przydzielić równolegle z tej samej bazy. Kolejność poniżej ułatwia sprawdzenie integracji.

| Kolejność | Karta | Zależności dostępne przed startem |
|---|---|---|
| 1 | [B-906 · przerwany zakup](zadania/b906.md) | D102, B-333 w FuelLedger i RefuelVolume, B-905 925bd1a5c, B-907 2fddceea3 |
| 2 | [B-941 · koszt historii](zadania/b941.md) | B-907 2fddceea3. Po integracji ponowić próbę awarii B-906 |
| 3 | [B-938 · zmiana firmy przy dystrybutorze](zadania/b938.md) | D102, D105, TruckModel i FuelQuote. Test modelu nie wymaga wyniku B-906 |
| 4 | [B-903 · zmiana paczki](zadania/b903.md) | P1 z codex-petla-maczka-s25, ADR 0273 |
| 5 | [B-940 · powtarzane Ready](zadania/b940.md) | B-801 5ad614363, B-902 c01be3c72 |
| 6 | [B-911 · konflikt bramek](zadania/b911.md) | ADR 0263, sterownik już wywołuje Slot i Update |
| 7 | [B-914 · bieg na HUD](zadania/b914.md) | D105, AMT, HudReadout i ShiftFeedback |
| 8 | [B-939 · reset sił](zadania/b939.md) | ADR 0263, WheelSettings i WheelDeviceProfile |
| 9 | [B-933 · odciążenie kabiny](zadania/b933.md) | B-317 22c3577cd, B-912 89dc5005c |
| 10 | [B-913 · sprężarka](zadania/b913.md) | Pneumatics i TruckAudioController, B-912 89dc5005c |

## Kontrola zakresu

Przed doborem 0 kart, po nim 10. Porównano kryteria odbioru z wierszami S28. Wszystkie 40 ścieżek jest unikalnych, w tym 20 istniejących plików gry i 10 nowych testów EditMode z metadanymi. Porównanie nazw plików z treścią 108 dokumentów UI, AI, KTL, świata runtime i kierownic dało 0 trafień. Osobno sprawdzono 11 kart scalonej fali 31. Przy scalaniu zachować wpisy STATUS.md z osobnych worktree.

- B-901 współdzieli WorldStreamer z KTL. B-930–932 wymagają koordynacji sterowników. W B-931 sam podgląd w PcWheel nie wystarcza do sprawdzenia jazdy. B-936 dzieli kontroler audio z B-913.
- B-915 i B-925 czekają na B-906. B-916 wymaga jeszcze B-901, B-906 i B-915. B-905, B-907 i B-908 są scalone.
- B-917–920, B-924 i B-935 mają otwarte decyzje właściciela. B-909–910, B-926–929 i B-942 pozostają w strumieniu AI zgodnie z D103.

## Dowody i następny krok

Cztery zestawy GIS przez wgpy.cmd dały 77/77 w 151,62 s. Log gis.log obok raportu w katalogu dowodów. Zmiany dotyczą tylko STATUS.md, zadania/*.md i WYNIKI.md. Bez implementacji, Unity, importu, renderów i pomiarów playera. Gotowość regionów UNVERIFIED.

Lider może sprawdzić zakres przez `git diff --stat 25e300746 codex-game-triage32-s25` i przekazać zadania/b906.md jako artifacts/g32-b906-s25/task.md. Po scaleniu kart powtórzyć EditMode oraz zmianę firmy w obu skórkach po awarii zakupu.
