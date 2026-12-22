# Q5-19 · 21.12 · BLOKADA Q5-09 · NIE

Na codex-ktl-q5-19-s25 git merge main zwrócił Already up to date (cb26e3362a, zawiera b19a7ab03f). Fabryka, pasy NMT, KtlReview, iterator 04/08, pokrycie 05, adapter 06, dane 07 i scalenia 08–18 obecne. Brakuje podłączenia Q5-09. W HEAD KtlWheelSeam.Check jest w teście, KtlReview go nie woła. SceneContact jest wyłącznie w artifacts. Stary contact.patch nie pasuje do KtlSurfaces.cs od linii 75. Zgodnie z warunkiem przed slotem zatrzymano odbiór. PHONE_RUN wyłączony decyzją lidera. Bez Unity, slotu, zmian gry, archiwum i aktywacji.

## Próby po wznowieniu

- stage.py utworzył prywatny input w worktree. Archiwum 4036 plików i 4034 wpisy. Migawka 03 z 9 zamianami, 2 kandydaty 07 i 6 combined/tiles 17 (092-092 z NMT 07). validate_export zwrócił zero błędów dla 4036/4036, kontrakt 2/2/1, SHA manifestu w input.txt. VillageModules village-1 w źródłach. KtlTrees i zgodność geometrii po imporcie UNVERIFIED. Odtworzenie przez wgpy.cmd ze zmienną PYTHONPATH ustawioną na ../../../artifacts/codex-ktl-q4-05-s25/deps;tools/worldgen.
- q509.patch obejmuje KtlReview, KtlSurfaces, SceneContact i meta. Zachowuje dekoder profili i etapowe Solid. git apply --check OK na HEAD. Aplikacja na drugiej kopii zgodna z kompilowaną kopią po normalizacji końców linii. Roslyn OK dla playera, eksperymentu, edytora i kompilacji testów KTL, ostrzeżenia CS0649 w WorldAtmosphere. GIS 77/77 wcześniej i 77/77 teraz (60,07 s).
- contact.txt opisuje powtórzenie offline.ps1 Q5-09 na kopii. KtlReader odczytał sekcje 1 i 4 obu kandydatów 07, odrzucił oba ucięte wejścia. Przed i po oznaczają symulację bez i z dopasowaniem SceneContact na tych samych danych 07. Trójkąty z GLB oraz model pojazdu poza Unity, bez PhysX i bez kompletu profili 17. Próba kończy się kodem 1.
- Knyszyn 090-108, 1024 pary, maks. kontakt 39,431 → 1,362 cm, powyżej 2 cm 7 → 0. Dodatkowe przekroje 14 → 20, maks. 39,829 → 0,754 cm. Straty kontaktu koło × krok w kierunku KTL → scena i odwrotnie przy 49 m 372/289 → 0/0, przy 1624 m 126/121 → 0/0.
- DW678 092-092, 1024 pary, maks. 1,288 → 1,288 cm. Przy 301 m poza jezdnią 378/274 → 378/274 strat i 505/423 próbek bez dodatniego Fz po zmianie. Sama granica nie wyjaśnia strat na całym przejeździe. WORKING_VALUE 4 m/s, 5 ms, solo tractor_4x2_generic. Brak podstaw do odbioru.

## Baza i werdykty

Wzorzec codex-ktl-odbior-unity-s25/retest/final. Na 12 288 m p50/p95/p99/max 0,831/1,386/2,042/991,53 ms, 6 klatek >100 ms, 6 Ready, 5 zwolnień, szczyt próbek Unity 320,99 MiB. Ready 1018/700/800/704/336/258 ms. Obejrzano zestawienia 24+24 bazowych PNG z obu pogodowych wariantów High. Nazwy zgodne z cameras.txt, 1280×720, zero czarnych lub brakujących. detail-1 ostra granica materiału, 27,1 cm w bazie DW678. detail-3 zęby przy drodze. 121-090 bez czytelnej tafli. Wszystkie wyniki po zmianie w playerze UNVERIFIED, w tym FOV, zdjęcia, CSV, publikacja, GC, postoje, błędy playera, raycasty i telemetryczny przejazd. NIE oznacza brak odbioru. Poniżej kadry i kryteria do potwierdzenia.

|Q5|Werdykt|Brakujący dowód|
|---|---:|---|
|08|NIE|DW678 do 092-087, suma publikacji ≤4 ms/klatkę WORKING_VALUE, zero publikacji >100 ms, Ready i postoje|
|09|NIE|DW678 i Knyszyn, po 1024 pary, zero chybień, ≤2 cm, koła w obu kierunkach|
|10|NIE|oba szwy i zbliżenia, ciągłość barwy i UV|
|11|NIE|121-090, powierzchnia tafli i wyspy|
|12|NIE|121-090, przekroje i widok brzegu|
|13|NIE|109-078, 082-085, 087-063, 080-080, zgodność masek pól|
|14|NIE|te same pola i widok z drogi, brak dubli miedz|
|15|NIE|095-140, 096-142, 101-139, drzewa/ha i LOD|
|16|NIE|cztery wsie jak w 13, biblioteka i warianty z drogi|
|17|NIE|detail-3, 761620/578815, przekrój i 20 pozycji granicznych|
|18|NIE|detail-3, 092-091/092-090, ciągłość pobocza pod kołem|

## Wznowienie przez lidera

Na gałęzi integracyjnej sprawdzić i włączyć q509.patch. Wyjaśnić straty DW678 bez maskowania wyniku. Po integracji wznowić Q5-19 przez git merge main i sprawdzić obecność SceneContact oraz wywołania Check w KtlReview. Ustawić KTL_INPUT i KTL_PROFILE_INPUT na prywatny input oraz KTL_Q509_DIR na candidate Q5-07. Potem pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-ktl-q5-19-s25 i Release w finally. Import obu High, BakeTrees, EditMode/PlayMode, LabBuild.Review i trzy przebiegi Probe według WYNIKI odbioru 21.12. Nie przenosić do zwykłego playera.
