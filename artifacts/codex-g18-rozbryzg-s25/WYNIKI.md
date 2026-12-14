# B-413 · Szum na mokrej drodze

Moduł 711350fe9, testy B-413 4/4 PASS. Pełny EditMode Win64 FAIL. Slot heavy g18-rozbryzg-s25 zwolniony w finally.

## Pomiar bez urządzenia audio

Przed wdrożeniem sprawdzono Wave15RainTransitionTests (mokrość) i AmbientAudio (brak obwiedni rozbryzgu). RoadWetness.Value ma zakres 0..1. W jednym przebiegu porównano niezmieniony LayerMath.TyreGain dla stałego ID mokrego asfaltu z osobną obwiednią SprayTail.Advance. To dwa sygnały, bez sumowania. Nie mierzono miksu. Prędkość 0,75 skali TyreGain, krok 0,25 s, wszystkie wejścia syntetyczne WORKING_VALUE.

| Opad | Mokrość | Przed, toczenie | Po, dodatkowa obwiednia |
|---|---:|---:|---:|
| trwa | 1 | 0,7469469 | 0,75 |
| ustał | 1 | 0,7469469 | 0,75 |
| brak | 0,5 | 0,7469469 | 0,375 |
| brak | 0 | 0,7469469 | 0 |

Osobna próba na mokrym przy zwalnianiu dała 1 → 0,5 → 0,25 po 0,0625 s postoju → 0 po kolejnej sekundzie. Docelowy poziom to iloczyn prędkości i mokrości. Rampa pełnego zakresu 0,25 s WORKING_VALUE. Opad jest etykietą próbki, do modułu trafia mokrość drogi.

## Weryfikacja

- EditMode.xml z pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64. Z 2204 testów 2013 przeszło, 189 pominięto, 2 błędy poza kartą. Ich obecność przed zmianą UNVERIFIED.
- PadKeyboardInputTests.Store_MigratesV0_BareOverrides_AndRejectsCorrupt_AndClamps oczekiwał 1, uzyskał 7.
- TrailerAxleSyncTests.ArtPrefab_ContactShadows_FollowAllSuspensionPivots otrzymał null.
- budget.txt zawiera wynik czterech zestawów GIS, 77/77 w 99,57 s.

Zmieniono Audio/SprayTail.cs i Tests/EditMode/Wave18SprayTailTests.cs wraz z .meta pod game/Assets/_Project oraz STATUS.md i dowody. Testy wiążą delegaty przez refleksję z powodu braku referencji Game.Audio w EditMode. Unity utworzyło nieśledzony game/Assets/_Project/UI/Resources/CabDisplay/Nav/bialystok-antoniuk_route.bytes.meta poza kartą. Pozostawiono bez commitu.

Bez WAV, miksera, scen, importu świata i zmian wizualnych. Visual QA nie dotyczy. Lider powinien sprawdzić dwa błędy na bazie i w B-440 podać RoadWetness.Value oraz znormalizowany moduł prędkości do jednej instancji na pojazd.
