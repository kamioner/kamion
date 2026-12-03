# B-152 · most DW676 w Supraślu

**Wynik.** PASS offline dla `dw676-suprasl-08` na gałęzi `codex-b152-s25`. Oba końce poręczy wschodniej kładki schodzą łukiem w kapę. Dwa skośne umocnienia osłaniają czoła i boki przyczółków i schodzą do gruntu. Wymiary kształtów to `WORKING_VALUE`. Przebieg mostu wykorzystuje OSM, a rzędne stóp skarp lokalny NMT GUGiK 2025 z arkusza `N-34-107-B-c-2-3`. Ortofotomapę GUGiK i archiwalne ujęcia `suprasl_most_rzeka` oraz `suprasl_most_cab` wykorzystano do porównania kształtu i ustawienia kamer. [Źródła](../../art-source/world/landmarks/suprasl_church/REFERENCJE.md) · [Archiwum High clear](archiwum-clear.png) · [Archiwum High overcast](archiwum-overcast.png)

| Pomiar z wycinka | Przed → po |
|---|---|
| Wysokość osi końcówki poręczy względem kapy, południe i północ | +1,12 m → −0,10 m. Powrót zajmuje 1,65 m wzdłuż osi mostu i ok. 2,00 m w rzucie poziomym poręczy |
| Profil południowy w osi mostu | Pionowe czoło, 1,74 m nad NMT przy ścianie → bieg 4,50 m, spadek 2,10 m, kąt 25,0° |
| Profil północny w osi mostu | Pionowe czoło, 1,58 m nad NMT przy ścianie → bieg 4,50 m, spadek 2,16 m, kąt 25,7° |
| Trójkąty obiektu High / Low | 4 538 / 2 122 → 4 686 / 2 206, czyli +148 / +84 |

**Kontrola.** Porównanie siatek daje zgodne wierzchołki i indeksy jezdni, pomostu, oznakowania, barier W-beam i kolizji. Dolna granica skrajni w wycinku wynosi 5,51 m w obu wariantach. Umocnienia są co najmniej 23,73 m od osi rzeki OSM w wycinku. Pytest 93/93, w tym 0221, 0238, v3.1, hero bridge i regresje mostów ADR 0320. [Pomiary JSON](pomiary.json) · [Pytest](pytest.log)

**Obrazy.** Obejrzano cztery kadry przed/po w Blenderze EEVEE dla obu wariantów oświetlenia. Lewa kolumna przed, prawa po. Od góry kabina, rzeka, przyczółek południowy, północny. Wycinek korzysta z uproszczonego renderingu GLB i zastępczej tafli wody. [Clear](porownanie-clear.png) · [Overcast](porownanie-overcast.png) · [Przyczółek południowy z bliska](ab-poludnie-clear.png) · [Przyczółek północny z bliska](ab-polnoc-clear.png)

**Pliki.** Override `Data/Regions/dw676-suprasl-08/overrides.yaml`, generatory `tied_arch.py` i `truss_bridge.py`, regresja `tests/gis/test_hero_bridge.py`, ADR 0320, backlog i `STATUS.md`. [Lista](zmienione-pliki.txt) · [Generator wycinka](proba.py) · [Render](render.py)

**Pozostało.** Pełny kafel, styk skarp z konformowanym terenem w Unity, dojazdy kładki i koszt klatki są `UNVERIFIED`. Wymiary poręczy i skarp wymagają potwierdzenia terenowego. Modyfikacja tekstury rzeki z listy krytyka jest poza B-152. Geometria korzysta z istniejącego materiału `bridge_concrete_revetment`.

**Lider po publikacji #12.** Po integracji odświeżyć jeden kafel, `dw676-suprasl-08`. Zachować stan przed na dwóch kamerach High. Zająć slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b152-integracja`, wygenerować `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/roads/build_world.py --region dw676-suprasl-08`, zaimportować `pwsh scripts/import-region.ps1 -Region dw676-suprasl-08 -BuildTarget Win64`. Wykonać `pwsh scripts/visual-qa.ps1 -Scene WorldC_High -Tier High -Pc -BuildTarget Win64 -Lighting clear -Cameras 'suprasl_most_rzeka,suprasl_most_cab'` i powtórzyć z `-Lighting overcast` w osobnym katalogu. Obejrzeć osadzenie stóp, obie końcówki, styk poręczy z dojściami i przejechać most w playerze. Zwolnić slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner b152-integracja`.
