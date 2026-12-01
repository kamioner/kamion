# Build Windows #12

## Zakres

| Wariant | Wejście do builda | Oczekiwany zestaw | Sceny regionów |
|---|---|---|---:|
| Etap 1 | `-RegionsFile Data/build_regions.d67-etap1.json` | `d67-full` + 14 kafli DW669, S8 i DW671 = 68 | 272 |
| Etapy 1 i 2 | tokeny etapu 1 przez `-Regions` i `-RegionsFile Data/build_regions.d67-etap2.json` | etap 1 + 13 kafli DW678 = 81 | 324 |

Plik etapu 2 samodzielnie wybiera korytarz DW678 z kotwicą `dw669-wiadukt` i bazą `d67-full`. W #12 zachowujemy pozostałe drogi etapu 1. Unity łączy oba argumenty i usuwa powtórzenia. Po cztery sceny na region (Low, High, Low Tile, High Tile) plus sceny bazowe, w tym Boot i DrivingLab. Skład playera powstaje w pamięci na podstawie katalogu zarejestrowanego przez skrypty fal. Budujemy bez `-RegionsAllowMissing`, `-WorldLow` i `-Development`. Podział na paczki regionów pozostaje odroczony na PC zgodnie z ADR 0234 §9.

## Kolejność dla lidera

1. Po zakończeniu fali 20 zintegrować skrypty #12, odebrane wyniki fali 19 i poprawki z tabeli redo. Dodać etap 2 po `final.ps1 -VisualAccepted` fali 20. Zachować grafy, manifesty, trasy, linki, zasoby nawigacji i GLB z tego samego stanu. Po redo powtórzyć audyt szwów i eksport zależnych tras, jeśli zmieniły się dane wejściowe. Etapy 3–6 mają odrębne bramki w `artifacts/lead-s25/w21-24-preflight.md`.
2. Skorzystać z osobnego worktree na gałęzi `build12-s25`. Udostępnić gotowe kafle przez junction `Data/raw/derived` według reguł repozytorium i przygotować kabinę LOD0 oraz wygenerowane prefaby TRAKT i naczepy wraz z `.meta` (procedura TruckBuild z #11). Przy Unity obowiązuje slot heavy, blokada PHONE_RUN i jeden proces na projekt. Zatwierdzić czysty snapshot Git. Polecenia uruchamiać na pierwszym planie.

   ```powershell
   $stage = 1  # 2 po akceptacji DW678
   uv run --no-project python -B scripts/build12-scope.py --stage $stage --mode reimport
   pwsh scripts/cab-lod0.ps1 -Require
   $import = 'artifacts/regen-wave-18-s25/reimport-all.ps1'
   pwsh -NoProfile -File $import -Build12Stage $stage -Lanes 1 -WhatIf
   pwsh -NoProfile -File $import -Build12Stage $stage -Lanes 2 -WhatIf
   # Ustawić liczbę kolejek według pomiaru na docelowym worktree.
   pwsh -NoProfile -File $import -Build12Stage $stage -Lanes 1
   pwsh scripts/build-12.ps1 -Stage $stage
   ```

   Reimport korzysta z mechanizmu fali 18, lecz rozwiązuje rozszerzony inwentarz przez `-Build12Stage`. Każdy worker sam bierze slot heavy. Przy wznowieniu użyć tej samej rewizji, etapu i liczby kolejek. Zachować katalog `artifacts/build12-s25/run/etapN/reimport/<pełny-HEAD>` oraz istniejące workery do wznowienia. Po zakończeniu ma być `reimport.complete` dla tego HEAD, komplet scen i brak nowych pominiętych prototypów. Potwierdzić czyste `game/ProjectSettings/`, `game/Packages/` i `.asmdef`. Gdy Unity zapisze różnicę w QualitySettings przy początkowo czystym drzewie, wykonać `git checkout -- game/ProjectSettings/QualitySettings.asset`.

3. Odebrać VQA zgodnie z tabelą poniżej i dopiero wtedy uruchomić player build.

   ```powershell
   pwsh scripts/build-12.ps1 -Stage $stage -Build
   # Użyć katalogu z wiersza EXE, w artifacts/build12-s25/etapN/win/.
   $buildDir = '<katalog z logu>'
   $meta = Get-Content -Raw (Join-Path $buildDir 'build.json') | ConvertFrom-Json
   uv run --no-project python -B scripts/build12-scope.py --stage $stage --mode scenes --log $meta.log
   uv run --no-project python -B scripts/package-windows.py $buildDir --dry-run
   ```

   Zachować `build.json`, `build-id.json`, `Kamion.content.json`, `Kamion.top.txt`, log scen i log suchej próby. Sprawdzić launchery zgodne z nowymi scenami oraz obecność `kamion-nav-odbl.zip` na liście paczki. Identyfikować build po `gitSha` i `contentSha256`. Przed wydaniem publicznym obowiązuje przegląd ODbL przypięty do hashy playera i oferty (docs/12 §5).

## Rozmiar i miejsce

- #11, `11a8220e84`, `contentHash=91cfc1d66955`: `BUILD_RESULT size=29 790 082 031 B` (~29,8 GB, 27,74 GiB). Katalog z dodatkami według logu to 28 415,4 MiB. Sucha próba zgłosiła 28 410,0 MiB danych do ZIP przed kompresją. Źródła: `artifacts/lead-s25/b11final-build.log`, `package-build11-dry-run.txt`.
- `WORKING_VALUE` dla katalogu #12: **35 GiB** z etapem 1 i **42 GiB** z oboma etapami, po zaokrągleniu proporcji 68/54 i 81/54 dla zmierzonej bazy. To próg do sprawdzenia wzrostu, bo współdzielone materiały i wielkość kafli zmieniają koszt regionu. Przy przekroczeniu porównać bajty w raportach treści i największe zasoby z #11, zwłaszcza tekstury, siatki, kolizje i duplikaty między scenami. Rozmiar ZIP jest `UNVERIFIED` do rzeczywistego spakowania. Zapisać osobno bajty katalogu, payloadu, ZIP-u, oferty ODbL i szczyt użycia dysku.
- Na tym samym woluminie na sam player i roboczy ZIP założyć 2 × 35/42 GiB, a z dodatkową kopią do próbnego rozpakowania 3 × 35/42 GiB. Stosować 40 GiB rezerwy (WORKING_VALUE) oraz osobno zmierzyć potrzebny przyrost zimnej `Library`, plików tymczasowych Unity i ewentualnego starego ZIP-u. Liczyć od faktycznie wolnego miejsca po imporcie.
- Reimport ma inny budżet. Liczy na największą kolejkę koszt kafli i 12 GiB na robotnika, odejmuje zgodne checkouty, dolicza staging i 40 GiB rezerwy. Przed publikacją liczy również pełny koszt kopiowania zmienionych scen. Dla #11 faktyczny plan `-Lanes 2` wymagał **201,38 GiB**, przy 215,32 GiB wolnych. Odczyt w checkoutcie przygotowawczym #12 z GLB etapu 1, jeszcze bez zaimportowanych scen, dał **203,74 GiB** dla jednej kolejki i **215,74 GiB** dla dwóch. Na C: zmierzono wtedy **81,08 GiB**. Na docelowym projekcie przeliczyć dokładnym `-WhatIf`, bo istniejące sceny mogą podnieść koszt oraz dochodzi publikacja i kwarantanna. Etap 2 ma koszt `UNVERIFIED` do kompletu GLB i pomiaru po fali 20. Przy obecnym zapasie dysku reimport nie mieści się nawet na jednej kolejce.

## Odbiór wizualny i redo

Źródłowe `before` i `after` są w `artifacts/regen-wave-19-s25/vqa/`. Recenzja `artifacts/lead-s25/w19-visual-review.md` wykazała odłamki w Starosielcach już w bazie. To nadal bloker odbioru. Poniżej kolejność dla lidera po fali 20.

| Kafle | Zmiana lub weryfikacja | Kadry High do powtórzenia w obu pogodach |
|---|---|---|
| **`dw669-starosielce`, `dw669-wiadukt`** | Usunąć odłamki na skarpie, poprawić lico i styk muru z terenem po obu stronach szwu. Podejrzenie dotyczy siatki terenu lub muru, do potwierdzenia w GLB. Zachować oba kierunki DW669 i łączniki DW678. | Starosielce `route-s1834,route-s1427`; Wiadukt `route-s0525,route-s0875` |
| `dw671-jezewo-01`, `dw671-jezewo-02`, `dw671-jezewo-03`, `s8-08`, `s8-09`, `s8-11`, `s8-12` | Przebudować pola po integracji `fable-corn-s25`. Przyjąć razem nowy atlas regionalny i nowe siatki. Przy okazji poprawić stożki przy wiaduktach w 09/11 i uskok pola w 12. | `chase,edge-south` w Jeżewie i 08/11; 09 `edge-east,edge-south,route-s0491`; 12 `edge-east,roundabout-05-above`; 11 `route-s2000` |
| `s8-09` | Radule po wykonanym redo nadal wymaga dopracowania materiałów i detali. Dodać kamerę kościoła w danych authored i zachować stary kadr do porównania. | `cab-left,chase` i dedykowany kadr kościoła |
| `dw669-bacieczki`, `bialystok-knyszynska` | Poprawić teren przy DDR i barierę w Bacieczkach oraz pofałdowany płat kostki na Knyszyńskiej. | `route-s1149`, `seam-w-back-into-tile` |
| `dw669-paderewskiego`, `s8-06`, `s8-10`, `dw671-jezewo-01` | Sprawdzić rzeczywisty start Paderewskiego i kamerę. Zweryfikować pas rozdziału i brak barier S8 oraz pobocze DW671 na otwartych referencjach. Poprawić linię nachodzącą na P-10. Redo geometrii po potwierdzeniu błędu. | `chase`, Jeżewo `route-s0152,route-s0455` |

Do porównania użyć tych samych kamer, FOV i rozdzielczości co w bazie. Na szwach sprawdzić obraz lokalny (`-Neighbours none`) oraz z dostępnymi sąsiadami (`-Neighbours auto` albo jawna lista). Szwy DW678 w obu kierunkach, w tym Krywlany ↔ Wiadukt ↔ `dw678-01` i koniec `dw678-13`, odebrać wg procedury fali 20 i jej listy 14 szwów. Przykład po imporcie w projekcie integracyjnym, ze slotem heavy i przy wolnym PHONE_RUN.

```powershell
$evidence = 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-build12-prep-s25'
$owner = 'build12-s25-vqa'
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { throw 'Nie uzyskano slotu heavy.' }
try {
    foreach ($lighting in 'clear','overcast') {
        pwsh scripts/visual-qa.ps1 -Scene World_dw669-starosielce_High -BuildTarget Win64 -Pc -Tier High `
            -Width 1920 -Height 1080 -Lighting $lighting -Cameras 'route-s1834,route-s1427' `
            -OutputDir "$evidence/vqa/after/dw669-starosielce/$lighting"
        if ($LASTEXITCODE) { throw "VQA zakończone błędem ($lighting)." }
    }
}
finally { pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner }
```

Obejrzeć PNG z obu faz, także zbliżenia styków w pełnej rozdzielczości. Zapis odbioru powinien wskazać scenę, kamerę, pogodę i SHA. Wcześniejsze kadry to baza do porównania po redo.

## Pomiary w playerze

- Powtórzyć komplet 34 przebiegów #11 z tym samym sprzętem, sterownikiem, D3D11, rozdzielczością 1920×1080, borderless i VSync 0. Low/30 i High/60 osobno. Matryca obejmuje `knyszyn-w` i `dk65-07`, osiem ciężkich kafli miejskich i region C w kamerach pomiarowych i w kabinie, oraz pary A/B lusterek II, kart liści i far ring. #11 miał 29/34 PASS, pozostałe 5 to przekroczenia budżetów tris/DC w High mimo stabilnych 60 FPS. Porównać do tych samych przebiegów i zachować klasyfikację referencja/emulacja/informacyjny z metadanych.

  ```powershell
  $exe = Join-Path $buildDir 'Kamion.exe'
  pwsh artifacts/build11-s25/measure.ps1 -Steps Measure,Summary -Exe $exe -SlotOwner build12-s25-metrics `
      -OutDir "artifacts/build12-s25/etap$stage/pc-baseline"
  ```

  Skrypt zachowuje historyczny tytuł „Build #11” w podsumowaniu. Tożsamość bieżącego pomiaru brać z EXE, `build-id.json` i metadanych. Do porównań zapisać p50/p95/p99 klatek, GPU i CPU, piki przy streamingu, tris/DC, RAM/VRAM, start sceny oraz logi wyjątków i zamknięć szwów.
- Dodać przejazdy z kabiny i pomiary z aktywnym streamingiem na DW669 (Starosielce/Wiadukt/Krywlany), S8 (kontynuacja z `s8-05` i łącznice `s8-11 ↔ s8-12`) i DW671 (Jeżewo–Tykocin). Sprawdzić przejazd w obu kierunkach, naczepę, styk kolizji, doczytanie kafla, zapory, nawigację oraz spawn Paderewskiego. Dla etapu 2 przejechać też od Krywlan do końca DW678 i w drugą stronę, z kontrolą właściwych łącznic i ograniczeń zestawu z `Data/Plans/d67-etap2/hgv.csv`. Użyć tego samego punktu startu, trasy i prędkości między powtórkami. Sprawdzić w logu, czy mierzony szew faktycznie został przekroczony.
- W Boot sprawdzić dostępność nowych grup, uruchamianie nowych startów i stan kafli przejazdowych. Powtórzyć smoke testy lusterek, sterowania, dźwięku i nawigacji z procedury #11. Po udanym odbiorze uzupełnić `CO-NOWEGO-12.md`.
