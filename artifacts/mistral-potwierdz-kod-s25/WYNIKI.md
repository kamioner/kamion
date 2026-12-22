# mistral-potwierdz-kod-s25 — WYNIKI (weryfikacja ustaleń Groka, kod gry)

Data: 2026-12-22 ~14:20–15:00. Zakres: **tylko odczyt** — bez zmian kodu/danych, bez Unity, bez build_world. Worktree `mistral-potwierdz-kod-s25` @ `7957d6f9cf`; wszystkie sprawdzane pliki są **blob-identyczne z main `731fad767e`** (zwerysowane `git diff main HEAD -- <plik>` dla każdego pliku z ustaleń), więc czytanie worktree = czytanie main.

Wejście: `artifacts/grok-zc-{00,02,05,07,08}-s25/USTALENIA.tsv` (zc-08 ma tylko nagłówek; zc-01/03/04/06/09-15 nie wydały TSV — status „ponów"/limit). **13 ustaleń P1/P2** sprawdzonych pozycja po pozycji, z cytowaniem linii i `git log`.

## Werdykty — podsumowanie

| werdykt | liczba | pozycje |
|---|---|---|
| POTWIERDZONE | 8 | ZC00-B (P1), ZC02-C, ZC05-A, ZC07-A…E (P2) |
| JUŻ NAPRAWIONE (dziś na main) | 5 | ZC00-A/C/D (P1, jedna przyczyna), ZC02-A/B (P1) |
| FAŁSZYWE | 0 | — |
| UNVERIFIED (jako werdykt) | 0 | — (uwagi UNVERIFIED w tabeli) |

Szczegóły: `potwierdzone.tsv` (13 wierszy, werdykt + cytaty linii + używalność w grze + ranga + najmniejsza naprawa).

## JUŻ NAPRAWIONE dziś (2026-12-22, main) — dowody

- **Grupa G1 — audio one-shot volume=0** (ZC00-A/C/D, 3 ustalenia P1 = ta sama przyczyna: fabryka `MakeSource`/`Source` dawała `volume = 0` też one-shotom, a Unity 6 `PlayOneShot` skaluje `AudioSource.volume`): fix **caf0131605** (11:24), merge **beba649293** `grok-kod-audio-s25`. Obecnie `EngineAudio.cs:229` i `TruckAudioController.cs:391`: `s.volume = loop ? 0f : 1f;`; `_events`/`_oneShot`/`m_OneShot`/`m_TrailerRattleSource` tworzone z `loop:false` (EngineAudio.cs:193-194, TruckAudioController.cs:253, CabMechanisms.cs:42), PlayOneShot bez zerowania (EngineAudio.cs:336,387; TruckAudioController.cs:625; CabMechanisms.cs:148). Test offline `tests/audio/test_oneshot_source_volume.py`: **5 passed** (uruchomiony przeze mnie dziś). Odsłuch w playerze: UNVERIFIED (bez Unity).
- **ZC02-A — GPS „za 500 m” przy 1 km dla Sharp*/UTurn** (P1): fix **ad9d8618ec** (11:22), merge **7f7b65f905** `grok-kod-gps-s25`. Obecnie `NavVoice.cs:207-213`: `if (idx == 0 && m != Maneuver.Continue) return 0;` (brak fallbacku B05) i `:397`: pusty plan nie zamyka progu (`if (n == 0) { Snapshot(...); return 0; }` przed `m_Said = tier`). `ManIndexKm` (:68-72) zwraca 0 dla Sharp*/UTurn.
- **ZC02-B — powtórzenia GPS po Compose/zmianie kafla** (P1): fix **ba4d83347c** (11:31), merge **7f7b65f905**. Obecnie reset tylko przy zmianie `PlanVersion` (`NavVoice.cs:376`), Compose tej samej trasy zachowuje `m_Said` (:381-389); `PlanVersion` w `RoutePath.cs:62/85/159`, Compose nie podbija (`NavTrip.cs:547-554`), prawdziwy plan podbija (`RoutePlanner.cs:459-461`, `RouteWorkQueue.cs:452`).

Te P1 byłyby widoczne graczowi na 5 czynnych ofertach (107,1 km) — audio start/stop i głos GPS przy zawracaniu — ale są już naprawione na main.

## POTWIERDZONE — uszeregowane (najpierw to, co gracz zobaczy na 5 czynnych ofertach)

1. **ZC00-B (P1) `AmbientAudio.BindUnderpasses` nigdy nie wołane z produkcji** — `AmbientAudio.cs:49-55`; grep: tylko definicja + testy (Wave21UnderpassMixTests.cs:71-72, Wave28B813Tests.cs:47,53); GUID `UnderpassMix` `a44334b755aa41fda667f3fcc3394238` brak w .unity/.prefab/.asset; `TruckAudioController.cs:283` tworzy `AmbientAudio` bez bindowania. **Na 5 czynnych ofertach**: trasa etap2 zaczyna się na kaflu `dw669-wiadukt` (`Data/build_regions.etap2-trasa.json`, też d67-etap1:9 / d67-etap2:6) — przejazd pod wiaduktem **nie zmienia akustyki**. Naprawa: w `TruckAudioController.cs` po `Configure` zebrać bryły podpokładowe i wywołać `m_Ambient.BindUnderpasses(listener, spans)`; odświeżenie przy `SwitchRegion` (NavStreamFollower.cs:626).
2. **ZC02-C (P2) reset `m_NoReturn` przy zmianie kafla** — `NavigationService.cs:207` `m_NoReturn = default;` (SwitchRegion, wywoływane z `NavStreamFollower.cs:626`); `NoReturnWarning.cs:20-21` `entered = inside && !m_Inside` → ostrzeżenie „punkt bez powrotu” wraca mimo pobytu w strefie; pokazuje `MiniMapView.cs:213` via `NavigationService.cs:100`; próbkowanie co 0,5 s `NavigationService.cs:289-295`. **Poza ofertami** — przy aktywnym celu wyciszone (`NoReturnWarning.cs:17-18,26`); dotyczy tylko free-drive przy krawędzi kafla. Naprawa: `NavigationService.cs:207` — zachować `m_Inside`, gdy nowy snap też jest w strefie.
3. **ZC05-A (P2) halo lamp poza listami LOD** — `TruckLampHaloBuilder.cs:186-187` `SetParent(r.transform)` bez dopisania `mr` do LOD; listy zapisywane przed Attach (`TruckAssetBuilder.cs:1051`→`:1074`, `TrailerAssetBuilder.cs:381`→`:431`); rigi przełączają tylko listowane renderery (`TruckVisualRig.cs:97-103,152-160`, `TrailerVisualRig.cs:96-111`). Przy cull/LOD-zmianie nadwozie gaśnie, halo zostaje. **Widok gracza UNVERIFIED** (kamera blisko przy jeździe; efekt z daleka). Naprawa: dopisać renderery LampHalo do LOD0 w wywołaniach Attach i zapisać prefaby ponownie.
4. **ZC07-A (P2) `SceneStats.cs:43`** nie pomija `forceRenderingOff` (`if (!r.enabled || !r.gameObject.activeInHierarchy) continue;`) — potwierdza komentarz `CabMirrorAudit.cs:53`; `TruckPaintRound.cs:33` ustawia tę flagę, `VisualQaRunner.cs:605` liczy po renderze. Naprawa: `if (r.forceRenderingOff) continue;` w `SceneStats.cs`.
5. **ZC07-B (P2) `VisualQaRunner.cs:919` gałąź kwoff** — `if (any) r.sharedMaterials = mats;` bez `s_DiagMatRestore.Add(...)` (gałąź mat: :883 ma); klon kwoff nie trafia też do `s_DiagFlat`, więc renderer zostaje ze zmodyfikowanym klonem na kolejne kamery batcha (per-kamera :598/:602, restore :767-769). Naprawa: dopisać `s_DiagMatRestore.Add((r, r.sharedMaterials));` przed :919.
6. **ZC07-C (P2) `TruckPaintRound.cs:48-50`** — `PaintDiagnostic` przepisuje tylko `KamionVehicleEnv.hlsl`/`KamionToeParity.hlsl`; `TruckExterior.shader:154` `#include "KamionLampPools.hlsl"` zostaje względne, a shader ląduje w `Assets/_Generated/TruckPaintProbe/` → błąd kompilacji (w `TruckPaintProbe.cs:45-46` jest dobrze). Naprawa: dodać trzeci `.Replace` w `TruckPaintRound.cs`.
7. **ZC07-D (P2) `TruckPaintRound.cs:96`** — `GlassDiagnostic` pisze plik bez `Directory.CreateDirectory` (PaintDiagnostic :67 ma) → DirectoryNotFoundException na czystym drzewie. Naprawa: `CreateDirectory` przed zapisem.
8. **ZC07-E (P2) `TierCostProfiler.cs`** — backup :124-125, nadpisanie URP :140-148 (`ApplyModifiedPropertiesWithoutUndo`), przywrócenie tylko po pętli :200-201, `catch` :92 bez finally → wyjątek zostawia URP w ostatnim wariancie sesji. Naprawa: try/finally z `FromJsonOverwrite(urpBackup, urpAsset)` + `lodBias` w `TierCostProfiler.cs`. Zapis na dysk po wyjątku: UNVERIFIED.

Pozycje 4–8 są w assembly `Game.Editor` (`includePlatforms: ["Editor"]`) — **zero wpływu na gracza**, psują tylko pomiary/QA w edytorze.

## Zmienione pliki

Brak zmian kodu/danych (zadanie read-only). Nowe pliki tylko raportowe: `artifacts/mistral-potwierdz-kod-s25/potwierdzone.tsv`, `WYNIKI.md` (+ dopisek w `STATUS.md`), skopiowane też do `C:\Users\matma\Documents\Claude\kamion\artifacts\mistral-potwierdz-kod-s25\`.

## Liczby przed/po

- Ustaleń P1/P2 do weryfikacji: **13** → POTWIERDZONE **8**, JUŻ NAPRAWIONE **5**, FAŁSZYWE **0**, UNVERIFIED **0**.
- Naprawy dziś na main powiązane z ustaleniami: 3 commity (`caf0131605`, `ad9d8618ec`, `ba4d83347c`) w 2 merge'ach (`beba649293`, `7f7b65f905`).
- Test dowodowy: `tests/audio/test_oneshot_source_volume.py` **5 passed** (offline, dziś).
- `git status` worktree przed commitem raportu: czysty (poza plikami raportowymi).

## Czego nie zrobiłem (i dlaczego)

- Bez Unity / build_world / visual-qa (zakaz zadania) → odsłuch audio, widok halo z daleka, geometria soffitu dw669-wiadukt, zapis URP po wyjątku = **UNVERIFIED**.
- Nie uruchamiałem testów budżetowych ani nav-runner (poza jednym testem offline audio) — zadanie „tylko odczyt”; testy fixów nav są w commitach fixów (`NavVoiceTests.cs`, `NavTripComposeVoiceTests.cs`).
- Nie przeglądałem katalogów grok-zc bez USTALENIA.tsv (status „ponów”/limit — brak wyników do weryfikacji).

## Następny krok dla lidera

1. Zlecić naprawę **ZC00-B** (P1, jedyny potwierdzony widoczny na 5 czynnych ofertach): podpiąć `BindUnderpasses` w `TruckAudioController.cs` + odświeżanie przy SwitchRegion; kafel `dw669-wiadukt` jest na trasie etap2.
2. Kolejka P2: ZC02-C (`NavigationService.cs:207`), ZC05-A (listy LOD w builderach), ZC07-A…E (QA edytorowe — można zgrupować w jedno zlecenie „VisualQA").
3. Scalić tę gałąź (tylko raport: `artifacts/mistral-potwierdz-kod-s25/*`, `STATUS.md`): `git merge --no-ff mistral-potwierdz-kod-s25`.
