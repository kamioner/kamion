# 0368 — Białystok, Bagnówka (2,0)

Status proponowany. Odbiór offline przez lidera, przejazd Win64 UNVERIFIED.

Budujemy pełne 2048 × 2048 m w EPSG:2180 od (781067, 595199) do (783115, 597247).
Kotwica (782091, 596223, 153.1 m PL-EVRF2007-NH) pochodzi z NMT 2061.
Pin wave-offline-nmt-bialystok-bagnowka i SHA w terrain.json. Orto wyłącznie do QA.

Trasa kontrolna prowadzi od szwu S jednokierunkowym wlotem Brzechwy
542953705 przez łuk 558751009 i zjazd 542953700 na Chełmońskiego 249688956
do Wygody. Graf kierunkowy daje 527,849 m. Na S zachowujemy osobno
przecięcia pierścienia 532791883 i 623065485. Do Sowlany sprawdzamy
drogi lokalne, bez wymuszania przedłużenia głównej osi na wschód.

Dopasowanie okręgu metodą najmniejszych kwadratów do 10 różnych punktów
osi 558751009 daje R 12,85 m (artifacts/bialystok-bagnowka/measure.py).
Obwiednia skrętu zestawu, legalność wjazdu HGV i działka UNVERIFIED.
Zapis OSM czterech dróg granicznych potwierdza jeden pas i 40 km/h na wlocie
Brzechwy oraz dwa pasy na Chełmońskiego. Brak tagu hgv nie rozstrzyga
o dostępie. Nie dodajemy zlecenia. Integracja szwów i katalogów po stronie lidera.
