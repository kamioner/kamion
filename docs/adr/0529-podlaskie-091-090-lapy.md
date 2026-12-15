# ADR 0529 — Łapy, podlaskie-091-090 (144/160)

Stan warunkowy. Odbiór offline, bez akceptacji playera. Na podstawie ADR 0203 i 0166.

## Decyzja

Siatka (-9, -10), EPSG:2180 [758539,574719,760587,576767], kotwica [759563,575743,121.72] PL-EVRF2007-NH. TERYT 2002, 2002063. Utrzymujemy pin NMT 2025 i orto RGB 2024 z prep3. Źródła GUGiK i © OpenStreetMap contributors ODbL, podlaskie-261108. Status licencji według manifestów.

Trasa kontrolna prowadzi od DW682 E przez Sikorskiego, Płonkowską i Brańską do DW681 S. Oba kierunki mają połączenie w grafie. Wariant S–E na łącznicy 1185442003 przecina obszar bez wykrytej nawierzchni w GLB (9 próbek). Zostawiamy oryginalny graf, wybieramy E–S i wymagamy kontekstu sąsiadów. W E–S jedyna próbka bez nawierzchni leży 0,169 m za szwem S. Nie utożsamiamy wyników QA z potwierdzeniem legalności przejazdu.

## Konsekwencje

Przed dopuszczeniem kierunku S–E sprawdzić geometrię łącznicy Brańska–Płonkowska w generatorze. Skontrolować krawężniki wlotów przy n2750466433, zamknięcia N/E oraz przejazd przez szwy po integracji. Brakuje potwierdzenia usług i dwuramiennych latarni dla konkretnych działek, więc bez wymuszenia wzorca centrum z fotografii 01. Nie wnioskować o zabudowie z samej granicy ADMS_A.

Odtwarzanie w prywatnym stagingu według PRZEPIS.md z codex-bialystok-plan-s25, z gotowym indeksem offline i manifestami prep3. Po build_region --offline-index uruchomić pod slotem heavy build_world --check-route, build_world --context --refresh-restrictions i export-route dla tego ID. Wyniki w artifacts/tile-podlaskie-091-090-s25/WYNIKI.md.
