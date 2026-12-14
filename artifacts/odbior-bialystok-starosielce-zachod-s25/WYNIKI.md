# Starosielce Zachód — DO POPRAWY

Odbiór po scaleniu c66324cee, ADR 0369. Brakuje obrazu i przejazdu Win64. Nie zmieniano danych regionu ani plików integracji poza pobraniem zmian z main.

## Generacja i testy

Prywatny run, NMT po korekcie wschodniej zgodny SHA-256 z terrain.json. [Świat](world2.log) 3350,2 → 3053,9 s, [eksport](export2.log) 403 → 403 punkty, 805 m. Kontrola 8 węzłów OK. [Spójność](qa2.txt) 33 → 33 poza trasą (30 końców pasów, 2 krawężniki, 1 przeszkoda), 0 → 0 na trasie. Do inspekcji także 10 ścian terenu powyżej 0,15 m, maks. 1,04 m.
[Pytest](retest.log) 100 PASS / 1 FAIL. Cztery wymagane zestawy budżetowe zielone. test_city_membership_and_seams wykrył rozbieżność kolumny właściciela kandydata Antoniuk–Bema. Integrator powinien uzgodnić CSV z generatorem.

## Pomiary statyczne w qa/seams.py

| Szew | Drogi przed → po | FAIL przed → po | Po scaleniu |
|---|---:|---:|---|
| [E DW669](po-dw669-starosielce.md) | 18 → 18 | 1 → 0 | Δ osi trasy 0 m |
| [N Porosły](po-bialystok-porosly.md) | 19 → 17 | 1 → 0 | Δ osi 0 m, sprawdzić w208193918, brak dopasowania w ±5 m przy przebiegu wzdłuż szwu |
| [S Klepacze](po-bialystok-starosielce-klepacze.md) | brak → 7 | brak → 0 | Δ osi 0 m, brak szerokości z roads_qa sąsiada dla w196782691 |

Przed scaleniem [E](dw669-starosielce.md) i [N](bialystok-porosly.md). Zmienił się zbiór porównywanych dróg. Zero FAIL nie rozstrzyga przejezdności. Trzy wpisy w route_links.bialystok-candidates.csv mają stan UNVERIFIED. Dla codex-bialystok-integ2-s25 pozostaje wyznaczyć dojazdy i włączyć połączenia w route_links, zweryfikować dostępność w katalogu i menu. [Najbliższe próbki](qa2.txt) tras DW669 i Porosłów leżą 507,824 i 1928,072 m od odpowiednich końców trasy kafla. Nie łączyć końców prostym odcinkiem. Klepacze wymagają osobnego przejazdu.

## Obrazy kontrolne

Po lewej ortofoto GUGiK z research/refs-bialystok-starosielce-zachod (manifest.csv), po prawej graf turkusowy i trasa żółta. Obejrzano układ ulic. O02 pokazuje skręt z Popiełuszki na północ, O06 boczny wlot od zachodu, O08 przebieg przy halach. Oś podąża za korytarzem ulicy. Z nakładki nie można ocenić krawężników, zapór ani materiałów.

![O02](O02.png)
![O06](O06.png)
![O08](O08.png)

## Bloker i wznowienie

[Obie próby Win64](enospc.txt) zakończone exit 1 przy rozpakowaniu pakietów Unity, ENOSPC, zmierzono 0 B wolnego na C:. Slot heavy zwolniony. W pierwszej próbie generator PBR pominął asphalt_detail_photo z powodu braku zdjęcia. Brak VQA High clear/overcast przed i po, par render–zdjęcie i przejazdów w playerze. Wszystkie pozostają UNVERIFIED.

Lider powinien zapewnić miejsce na Library i import. W tym worktree z zachowanym run uruchomić `pwsh artifacts/odbior-bialystok-starosielce-zachod-s25/win.ps1` (obsługuje heavy). Sprawdzić seam_e_popieluszki, seam_n_elewatorska i elewatorska_techniczna w obu pogodach, porównać z refs, po integracji wykonać przejazdy Win64.
