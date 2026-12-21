# Q5-16 | village-1 | D107 offline

Gałąź codex-ktl-q5-16-s25, baza 34560b196c zawiera 04–07 (32faaf4544, 6c3a755c9b, c532484cbc, 64c58d2bf3). Zależności karty obecne. Integracja w sekcji 2 KtlRoot.Build. Odbiór wizualny otwarty.

## Wynik

Wektor w każdej kolumnie podaje liczby użyć wariantów 0,1,2,3. Pomiary w sondzie .NET przed publikacją siatek. Trójkąty obejmują całą zabudowę.

|Kafel|Dom|Stodoła|Gospodarczy|Trójkąty przed → po|Panele po|
|---|---|---|---|---|---|
|109-078|1,6,0,1|4,5,3,4|2,4,0,0|569 → 2440|189|
|082-085|4,5,5,0|3,8,6,5|3,1,1,4|890 → 4027|326|
|087-063|1,1,1,5|2,4,3,4|1,1,0,3|404 → 2073|178|
|080-080|3,1,4,2|2,3,8,3|0,3,0,0|554 → 2566|211|

133 rekordy (41 mieszkalnych, 92 rolnicze), w tym 3 kontekstowe na 082-085. 130 właścicieli, dachy spadziste 0 → 130, panele 0 → 904, trójkąty 2417 → 11106. Koszt playera UNVERIFIED. Funkcja rolnicza nie rozróżnia stodoły. Brak danych o dachu i okapie na wszystkich czterech próbkach. WORKING_VALUE obejmuje klasyfikację po rzucie, próg małego domu, nachylenie, paletę, wymiary, wejście na najdłuższej ścianie i zagłębienie 0,25 m poniżej minimum próbek obwodu. Może objąć małe domy miejskie. Kształty inne niż dwuspadowe z jawnym kodem pozostają płaskie. Bez nadwieszenia poza obrys, bez ręcznych overrides. Wariant zależy od ID i części, brak gwarancji różnych wariantów u sąsiadów.

## Walidacja

- compile.ps1 i compile.txt. Roslyn C# 9, kopia Core, Rendering, World i obu plików testów w jednym zestawie, symbole player i editor OK. Dwa wcześniejsze CS0649 w WorldAtmosphere. Granice asmdef i działanie Unity UNVERIFIED.
- probe.ps1 i Probe.txt. W katalogu check umieścić lokalne kopie czterech podlaskie-*.ktl z migawki audytu. Uruchomić z katalogu repo przez pwsh artifacts/codex-ktl-q5-16-s25/probe.ps1. KtlReader, dekoder NMT, Height, Buildings, Village i BuildingJobs.Execute na kopii. Kolekcje zarządzane zamiast Native, synchroniczne wykonanie, odbiornik Publish liczy geometrię. before.txt i after.txt zawierają skróty pozycji, identyczne przy ponownym odczycie. Brak podstaw powyżej NMT w wierzchołkach obrysu po zmianie. Próba i32 z kontekstem i właścicielem, okap 14 m, kalenica 16 m, podstawa 9,75 m, jeden Barn2. Bez symulacji PhysX.
- roof.py przez wgpy.cmd po sondzie. W roof.txt 1180 trójkątów dachów, po filtrze 0 zdegenerowanych (wcześniej 5). Na 082-085 jedna para rzutów przekracza 0,001 m² WORKING_VALUE, maksimum 0,0011322 m². Test obejmuje również trójkąty jednego dachu. Przenikanie 3D, widok fasad i kontakt na całym obwodzie UNVERIFIED.
- budgets.txt 77/77 PASS dla czterech wskazanych zestawów. blender.txt identyczny SHA-256 po regeneracji przez wgpy.cmd tools/blender/ktl_village.py.
- Pliki produktu obejmują KtlSurfaces.cs, Village.cs i VillageModules.cs z nowymi meta, KtlFactoryTests.cs, KtlFactoryPlayTests.cs, tools/blender/ktl_village.py, docs/LICENSES.md i STATUS.md. Moduły Blendera to płaskie komórki elewacji. Bryły powstają w BuildingJobs na obrysach BDOT.

## Lider i Q5-19

Po integracji 08–18 wykonać EditMode i PlayMode z KTL_INPUT, pomiary playera i porównanie przed/po Win64 D3D11 High 1280×720 clear i overcast. Wzorzec artifacts/codex-ktl-odbior-unity-s25/retest/final/photos/cameras.txt i seams z KtlReview, bez zmian pozycji, FOV i celu. Obejrzeć PNG, dodatkowe ujęcia z drogi zapisać osobno. Sprawdzić zwłaszcza 082-085, serie podobnych elewacji, styk z NMT po Q5-09 i koszt siatek oraz colliderów. Bez Unity, build_world, push i merge w Q5-16.
