# ADR roboczy — dominanta Suchowoli z obwodowej DK8

Status: propozycja do integracji fali 24. Powiązane ADR 0070, 0203, 0221 i 0320.

- `dw670-20` zastępuje render obrysu BDOT kościoła modelem `hero_building`, z zachowaniem obrysu i kolizji generatora. Dwie wieże mają 30,43 i 30,57 m, z grafitowymi hełmami. Trzony i detale elewacji to `WORKING_VALUE` odczytane z proporcji fotografii, które korygują zbyt długie ostrosłupy LoD2.
- `hero_prop` umieszcza Łuk Papieski na pozycji i osi OSM. Rozpiętość 44,00 m pochodzi z obwiedni OSM, wzniesienie kratownicy 23,0 m to `WORKING_VALUE`. W LOD2 dwie uproszczone wstęgi zachowują prześwit. Założenie podglądu to punkt obserwacji z planowanej osi z okiem na wysokości 2,6 m.
- Odczyt NMPT w dwóch wizytach kafla potwierdził wolne linie do górnych partii obu wież i łuku. Głaz Środka Europy pominięto, ponieważ 618/618 linii do jego modelowego wierzchołka było zasłoniętych. Podgląd Unity High ukazuje łuk niemal wzdłuż jego płaszczyzny.
- Progi odległości LOD przy `lodBias=1` wynoszą 85, 300 i 20 000 m (wartość końcowa jak dla podobnych dominant). Dla obu zasobów High na odcinku DK8 korzysta z LOD2 i łącznie 271 trójkątów na instancjach. Polityka Unity i estymator Python mają te same progi.
- Podgląd A/B porównuje istniejącą typologię i oba modele na scenie pomocniczej. Kadry z DK8 zachowują przesłony NMPT, kadry zbliżeniowe korzystają z NMT. Pełny przejazd na wygenerowanym kaflu jest `UNVERIFIED` do integracji fali 24.

Źródła i licencje podano w [rejestrze Suchowoli](../../art-source/world/landmarks/suchowola_church/REFERENCJE.md).
