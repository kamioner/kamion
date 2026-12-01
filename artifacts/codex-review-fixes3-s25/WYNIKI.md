# codex-review-fixes3-s25

Gałąź `codex-review-fixes3-s25`, baza `94e21db84`. Poprawiono 4 ustalenia P1 i 5 ustaleń P2 z dwóch przeglądów z 1 grudnia. [Przegląd zleceń](../codex-review-jobs-s25/REVIEW.md) · [Przegląd poranny](../codex-review-morning2-s25/REVIEW.md)

## Ustalenie → poprawka → test

| Ustalenie | Poprawka | Test i wynik przed → po |
| --- | --- | --- |
| P1 · dostęp na końcowych krawędziach | Ścisły planer stosuje bezwzględny zakaz na pierwszej i ostatniej krawędzi. `hgv=destination` dopuszcza dojazd do autorskiego celu i wyklucza tranzyt po obu stronach szwu. | `CargoEndObeysAbsoluteAccessAndAllowsDeliveryOnlyAccess`, `CargoCannotUseDeliveryOnlyRoadOnEitherSideOfTheSeam`. Zakaz na krawędzi placu i przejazd tranzytowy mogły przejść → `NoPath`. Lokalny dojazd do placu przechodzi. |
| P1 · przejezdność szwu | Ścisła trasa dochodzi do końca skierowanej krawędzi przy węźle brzegowym. Oba grafy muszą zgadzać się co do położenia węzła, końców polilinii i kierunku. | `StrictCargoRequiresTheSameDirectedCrossingAcrossBothGraphs`, `StrictCargoRejectsOffsetCarriagewaysAtTheSameGraphNode`. Prosta między jezdniami mogła przejść → odrzucono osobne jezdnie i przeciwny kierunek. Wspólne przejście ma 150 m w teście. |
| P2 · zmiana limitów zestawu | GPS unieważnia plan od bieżącego odcinka, usuwa stare ostrzeżenia i weryfikuje ponownie kolejne odcinki także podczas jazdy po trasie i przejścia między kaflami. | `LiveMassChangeReplansTheRemainingCargoAndPreservesOrdinaryChoice`. Trasa przy 12 000 kg przechodzi → dodanie 1 kg podczas prowadzenia unieważnia późniejszy odcinek. |
| P2 · przerwanie przewozu | Automatyczne przerwanie zapisuje powód dla pełnej mapy. Zapamiętany zwykły cel nadal jest w `nav.trip`. | `LeavingTheCargoCorridorKeepsOrdinaryDestinationAndShowsReasonOnTheMap` oraz test zmiany masy. Zapis `-` i podpowiedź wyboru punktu → `monki` i komunikat o przyczynie. |
| P2 · otwieranie mapy i wybór oferty | Mapa otwiera się od razu. Weryfikacja przebiega po jednym odcinku na klatkę. Przy wyborze gotowy plan jest używany ponownie po sprawdzeniu pozycji, orientacji, limitów, zestawu i dostępności scen. | `OfferSearchDefersWorkAndPlansAtMostOneLegPerStep`. Test dwóch odcinków wymaga 0 kroków przy zleceniu sprawdzenia i dwóch osobnych kroków do publikacji. |
| P1 · W1, nieaktualny GLB | Odciski `.world` i `.done` uwzględniają pliki kontekstu i przekroju czytane z sąsiednich kafli. Wszystkie konteksty fazy są gotowe przed pierwszym zapisem GLB. | `test_neighbour_seam_input_invalidates_cached_glb_and_import`. Bez zmiany odcisku po zmianie chodnika → 4 kombinacje odcisku i pliku odróżniają brak pliku, dodanie i zmianę treści. |
| P1 · W3, błędny kadr „przed” | Fale 20–24 zapisują istniejącą scenę przed pierwszą zmianą świata. Brak starszej sceny jest widoczny jako `absent` w `vqa/baselines.csv` przy odbiorze. | `test_wave_chain_records_baseline_before_any_write_and_rechecks_prepared_anchor`. `build → import → before` → `before → build → import` dla starej sceny. Nowa scena przechodzi odbiór z jawnym brakiem bazy. Wznowienie zachowuje status i kadry. |
| P2 · W2, stara baza kotwicy | Status bazy wiąże PNG z grafem, trasą i zweryfikowanym manifestem świata kotwicy. Pomyślna przebudowa przez bieżącą kolejkę zachowuje historyczny punkt odniesienia. | `test_anchor_baseline_signature_follows_import_sources` i test kolejki. Identyczny odcisk po podmianie grafu → zmiana grafu lub manifestu zmienia odcisk. Kolejka odświeża bazę po wymianie źródła i zachowuje ją po własnej przebudowie. |
| P2 · UI1, puste pliki scen | Eksporter wymaga niepustej sceny Low i Tile przed wpisem do katalogu. | `test_stage_registration_needs_imported_scenes_and_routes`. W reprodukcji przeglądu przechodziło 13 wpisów z pustymi scenami → kontrola obu wariantów po 0 B powoduje przerwanie przed zapisem katalogu. |

## Zmienione pliki

- GPS i mapa · `RoutePlanner.cs`, `RouteRestriction.cs`, `NavTrip.cs`, `NavigationService.cs`, `NavText.cs`, `NavStreamFollower.cs`, `FullMapView.cs`.
- Generacja i fale · `tools/worldgen/wave_preflight.py`, `tools/worldgen/roads/build_world.py`, `tools/worldgen/roads/seam_taper.py`, wspólne `artifacts/regen-wave-20-s25/wave-runtime.ps1` i `README.md`.
- Katalog, testy i dokumentacja · `scripts/export-region-catalog.py`, `NavTripTests.cs`, `tests/gis/test_region_catalog_0267.py`, `tests/gis/test_wave_preflight.py`, `tests/gis/wave-baseline-test.ps1`, `docs/adr/DRAFT-etap1-zlecenia.md`, `STATUS.md`.

## Weryfikacja i dowody

- PlayMode Win64 celowany **36/36**, w tym 26 w `NavTripTests`. EditMode Win64 **56/56**. Test śledzenia trasy Tykocin zmierzył **0 B GC przez 835 kroków**, 3,8 µs/krok w edytorze. [PlayMode](playmode-celowane.txt) · [EditMode](editmode.txt) · [Wybrane logi Unity](wybrane-logi-unity.txt)
- Szerszy PlayMode **38/39**. Jawny test zrzutów `Capture_Devices` ma ten sam `NullReferenceException` podczas inicjalizacji `DrivingLab` przed i po zmianach. [Przebieg szerszy](playmode.txt) · [Test na stanie bazowym](baseline/playmode.txt)
- GIS **78/78** w 60,49 s. Budżety **63/63 → 63/63** względem wyniku przeglądu zleceń. Testy fal i katalogu **15/15**. [Log pytest](pytest.txt) · [Wyniki XML](pytest.xml)
- Odbiór wizualny rzeczywistych kafli High clear/overcast ma status **UNVERIFIED**. Zlecenie ograniczało Unity do testów i wykluczało regenerację na rzeczywistych danych. Test kolejki wykonał zapis i weryfikację obu wariantów na atrapach. Brak PNG z rzeczywistych scen do obejrzenia. Progi szwu ścisłego GPS wynoszą 2 m od autorskiego punktu i 0,05 m między końcami po obu stronach, oba **WORKING_VALUE**. Brak pomiaru czasu otwierania mapy w playerze oraz odbioru rzeczywistych przewozów.

## Następny krok dla lidera

**Fala 19 wymaga osobnego sprawdzenia przed odbiorem.** Jej `chain.ps1` zapisuje `before` nowych kafli po imporcie, a znaczniki stanu sprawdzają obecność pliku. Zestaw logi importu z czasami zapisu PNG. Jeżeli kafel miał starszą scenę, odzyskaj jej kadry ze spójnej kopii. Jeżeli starsza scena nie istniała, zapisz to w odbiorze i obejrzyj kadry po imporcie. Przy zmianach danych szwów od rozpoczęcia fali zweryfikuj GLB po obu stronach i ponów generację dotkniętych kafli w osobnym oknie. Aktywna fala 19 i jej worktree pozostały poza wykonaniem tego zadania.

Do przeglądu commitów użyj `git log --oneline 94e21db84..codex-review-fixes3-s25`. Po odbiorze fali 19 i integracji poprawek uruchom na gałęzi wykonawczej `pwsh -NoProfile -File artifacts/regen-wave-20-s25/prepare.ps1 -Wave19Accepted`. Przed publikacją fali wykonaj `final` i obejrzyj PNG obu wariantów pogody.
