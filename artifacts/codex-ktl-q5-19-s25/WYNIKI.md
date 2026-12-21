# Q5-19 — BLOKADA, odbiór NIE

Baza 34560b196c. Przy kontroli codex-ktl-integracja-s25 wskazywała fa8ea8a098, już w main. Względem bazy tylko HANDOVER.md i merge-skip.txt. Nie scalano. PHONE_RUN nieobecny przy kontroli. Bez slotu i Unity. Nie aktywować w grze.

Fabryka KtlRoot.Build, cztery pasy po 256 i KtlReview obecne. Scalenia 32faaf4544, 6c3a755c9b, c532484cbc i 64c58d2bf3 potwierdzają Q5-04–07 w historii. Q5-04 i Q5-06 zawierają łatki, WorldStreamer nadal wywołuje fabrykę synchronicznie. Podłączenie całego Q5-05 i profili eksportu Q5-07 do danych odbioru UNVERIFIED. Na F:/kamion-archiwum/ktl-podlasie 4036 plików KTL, 4034 wpisy, schema/generator/library 2/2/1. Brak potwierdzonego zestawu z biblioteką Q5-16 i zgodnym manifestem. Archiwum bez zmian.

## Karty poza HEAD

Każdy werdykt NIE oznacza brak podstaw do odbioru. Liczba commitów gałęzi poza HEAD przy kontroli. Wszystkie kadry i pomiary po integracji UNVERIFIED.

|Q5|Commity|Brakujący dowód|
|---|---:|---|
|08|6|DW678 do 092-087, suma publikacji ≤4 ms/klatkę WORKING_VALUE, zero publikacji >100 ms, Ready i postoje|
|09|5|DW678 i Knyszyn, po 1024 pary, zero chybień, ≤2 cm, koła w obu kierunkach|
|10|6|oba szwy i zbliżenia, ciągłość barwy i UV|
|11|4|121-090, powierzchnia tafli i wyspy|
|12|7|121-090, przekroje i widok brzegu|
|13|4|109-078, 082-085, 087-063, 080-080, zgodność masek pól|
|14|4|te same pola i widok z drogi, brak dubli miedz|
|15|6|095-140, 096-142, 101-139, drzewa/ha i LOD|
|16|5|cztery wsie jak w 13, biblioteka i warianty z drogi|
|17|4|detail-3, 761620/578815, przekrój i 20 pozycji granicznych|
|18|4|detail-3, 092-091/092-090, ciągłość pobocza pod kołem|

## Próby

Wzorzec z artifacts/codex-ktl-odbior-unity-s25/WYNIKI.md z 21.12, retest/final. Przed na 12 288 m p50/p95/p99/max 0,831/1,386/2,042/991,53 ms, 6 klatek >100 ms, 6 Ready, 5 zwolnień, szczyt próbek Unity 320,99 MiB, DW678 27,1 cm. Policzono 24 photos i 24 seams. Bez oceny obrazu i kamer. Po UNVERIFIED. Brak nowego CSV, pomiarów GC, postojów, publikacji, raycastów, telemetrii, testów Unity i kontroli błędów playera.

77 testów GIS przeszło w 75,34 s na HEAD (budgets.txt). Regresje po integracji UNVERIFIED.

offline-only.patch odtwarza eksperyment na kopii HEAD. Wyłącznie do diagnostyki, nie stosować w projekcie, bo zastępuje fragmenty źródeł wcześniejszymi wersjami. KtlRoot i KtlReview z 6f987661d5, WorldStreamer z 36d11241af, łatki Q5-04, publication i cover-profiles z Q5-08. git apply --check przeszedł dla połączonej łatki. Sama publication.patch nie pasuje do tych trzech plików HEAD. Próba offline.ps1 Q5-08 kompiluje wycinki przez .NET z zamiennikami funkcji matematycznych. offline.txt potwierdza 6 odczytów 092-092 do 092-087, 6 anulowań i 6 odrzuconych uszkodzeń, zamknięty szew, syntetyczny zegar 2+2 ms. Bez Jobs, PhysX i renderu. Pełna ścieżka w grze UNVERIFIED.

## Wznowienie przez lidera

Po podłączeniu Q5-04–18 i dostarczeniu zgodnych danych wznowić Q5-19 na zintegrowanym HEAD. Sprawdzić git log -1 --oneline codex-ktl-integracja-s25 i ponownie zweryfikować kod, manifest i PHONE_RUN. Dopiero wtedy pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-ktl-q5-19-s25 oraz Release w finally.
