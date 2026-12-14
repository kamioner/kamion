# Fala 17 gry · codex-game-triage17-s25

Baza main i HEAD 1c6849a17. Z 45 pozycji S22 fale 15 i 16 mają po 15 kart. Lider może równolegle zlecić B-341 i B-342 w oddzielnych worktree.
D102 pozostaje w B-322–325 i B-333 (PLN, cena paliwa z danych, 3 opłacone dostawy, firma na profil, północ symulacji). D103 dopuszcza ruch AI w B-334/335 na scenach testowych bez importu, aut zaparkowanych i pieszych.

## Czekające
Porównano nagłówki kart obu fal, zapisy fali 16 i typy w main. Brak OfferAcceptance, TrailerPickup, RampSettlement i DeliveryRecovery. B-309 i B-312 mają karty, ale brak TruckBayFit i TripClock. Uzupełnienie przewidują odpowiednio B-335 i B-325. Po scaleniach sprawdzić ponownie zależności i rozdzielić w czasie prace we wspólnych plikach.

| Pozycja | Brak w main | Uwagi |
|---|---|---|
| B-321 | B-320 | GameBootstrap.cs także w 329 i 332 |
| B-329 | B-312, B-320 | Uzgodnić z 321 i 332 |
| B-330 | B-312, B-320 | DrivingLabBootstrap.cs zajęty przez 317 |
| B-331 | B-316 | CompanyDirectory jest w bazie. NavTrip.cs także w 337 |
| B-332 | B-309, B-320 | DrivingLabBootstrap.cs zajęty przez 317, później wspólny z 330 |
| B-336 | B-319 | YardGuidance jest w bazie |
| B-337 | B-309, B-316 | NavTrip.cs także w 331 |
| B-338 | B-319 | FullMapView.cs także w 337 i 343 |
| B-339 | B-317 | CouplingCueGate jest w bazie |
| B-340 | B-316 | NavStreamFollower.cs zajęty przez 316 |
| B-343 | B-319 | DeliveryReceipt jest w bazie. Uzgodnić FullMapView.cs z 337 i 338 |
| B-344 | B-319 | DeliveryFrameWindow jest w bazie. Pomiar w Windows Player |
| B-345 | B-317, B-320 | Wymaga sprzęgnięcia i odtworzenia zapisu |

## Dowody i przekazanie
Na gałęzi codex-game-triage17-s25 zmieniono STATUS.md, ten WYNIKI.md oraz zadania/lustra.md i zadania/osie.md (karty w 61037e408). Karty fali 17 wzrosły z 0 do 2, ścieżki zapisu z 0 do 11. Grupowanie wierszy list zapisu fal 16 i 17 dało 84 unikalne ścieżki i 0 kolizji. Porównanie identyfikatorów z nagłówków trzech fal oraz tabeli z B-301–345 dało 45 wpisów i brak różnic.
Przez wgpy.cmd wykonano -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py — 77 passed in 93.54s.
Wyłącznie dokumentacja. Bez implementacji, Unity, visual-qa, importu, push i scalania. Lider może odczytać karty z gałęzi przez git show codex-game-triage17-s25:artifacts/codex-game-triage17-s25/zadania/lustra.md i analogicznie osie.md.
